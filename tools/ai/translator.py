"""
Machine translation with free tools – so translations do not cost Claude tokens.

Backends (choose with --backend, default "auto"):
  local   your own LLM server with an OpenAI-compatible API (LM Studio, llama.cpp, vLLM, Open WebUI, LiteLLM, Ollama /v1),
          set by environment variables: local_llm_url (…/v1, …/api or the full …/chat/completions), local_llm_model,
          local_llm_auth_token (optional, Bearer), local_llm_max_context_tokens (optional, default 8192; longer
          batches are split automatically)
  ollama  local model, free:   install https://ollama.com, then e.g. `ollama pull qwen2.5:14b`
                               (smaller models such as qwen2.5:7b work, but are weaker for ga/mt/lb/is)
  deepl   DeepL API Free key:  500 000 characters per month, set env DEEPL_KEY (https://www.deepl.com/pro-api)
  auto    DeepL for the languages it supports (if DEEPL_KEY is set); otherwise "local" if local_llm_url is set, else Ollama

Every result is checked: same number of strings, placeholders like {0} kept, all numbers kept.
"""
import json
import os
import re
import time
import urllib.error
import urllib.request

LANGUAGE_NAMES = {
    "bg": "Bulgarian", "bs": "Bosnian (Latin script)", "ca": "Catalan", "cs": "Czech", "da": "Danish", "de": "German",
    "el": "Greek", "en": "English (British)", "es": "Spanish (Spain)", "et": "Estonian", "fi": "Finnish", "fr": "French",
    "ga": "Irish", "hr": "Croatian", "hu": "Hungarian", "is": "Icelandic", "it": "Italian", "ja": "Japanese",
    "ko": "Korean", "lb": "Luxembourgish", "lt": "Lithuanian", "lv": "Latvian", "mk": "Macedonian (Cyrillic)",
    "mt": "Maltese", "nb": "Norwegian Bokmål", "nl": "Dutch", "pl": "Polish", "pt": "Portuguese (Portugal)",
    "ro": "Romanian", "ru": "Russian", "sk": "Slovak", "sl": "Slovenian", "sq": "Albanian", "sr": "Serbian (Cyrillic)",
    "sv": "Swedish", "tr": "Turkish", "uk": "Ukrainian", "zh-Hans": "Chinese (Simplified)", "zh-Hant": "Chinese (Traditional, Taiwan)",
}

DEEPL_CODES = {
    "bg": "BG", "cs": "CS", "da": "DA", "el": "EL", "en": "EN-GB", "es": "ES", "et": "ET", "fi": "FI", "fr": "FR",
    "hu": "HU", "it": "IT", "ja": "JA", "ko": "KO", "lt": "LT", "lv": "LV", "nb": "NB", "nl": "NL", "pl": "PL",
    "pt": "PT-PT", "ro": "RO", "ru": "RU", "sk": "SK", "sl": "SL", "sv": "SV", "tr": "TR", "uk": "UK",
    "zh-Hans": "ZH-HANS", "zh-Hant": "ZH-HANT",
}

PLACEHOLDER = re.compile(r"\{\d+\}")
NUMBER = re.compile(r"\d+")


class TranslationError(Exception):
    pass


class Translator:
    def __init__(self, backend="auto", ollama_url=None, model=None, deepl_key=None, style=""):
        self.backend = backend
        self.ollama_url = (ollama_url or os.environ.get("OLLAMA_URL") or "http://localhost:11434").rstrip("/")
        self.model = model or os.environ.get("OLLAMA_MODEL") or "qwen2.5:14b"
        self.deepl_key = deepl_key or os.environ.get("DEEPL_KEY")
        self.style = style
        self.local_url = os.environ.get("local_llm_url", "").strip().rstrip("/")
        self.local_model = os.environ.get("local_llm_model", "").strip()
        self.local_token = os.environ.get("local_llm_auth_token", "").strip()
        try:
            self.max_context = int(os.environ.get("local_llm_max_context_tokens") or 8192)
        except ValueError:
            self.max_context = 8192

    def translate(self, texts, lang, context=""):
        """German strings → target language, same order. Raises TranslationError if the result fails the checks."""
        if not texts:
            return []
        # Repeated texts (titles, instructions, "richtig/falsch" …) are sent once: fewer tokens, consistent wording.
        unique = list(dict.fromkeys(texts))
        if len(unique) < len(texts):
            done = dict(zip(unique, self.translate(unique, lang, context)))
            return [done[t] for t in texts]
        use_deepl = self.backend == "deepl" or (self.backend == "auto" and self.deepl_key and lang in DEEPL_CODES)
        if use_deepl:
            out = self._deepl(texts, lang)
        elif self.backend == "local" or (self.backend == "auto" and self.local_url):
            out = self._local(texts, lang, context)
        else:
            out = self._ollama(texts, lang, context)
        check(texts, out)
        return out

    def _prompt(self, texts, lang, context):
        return (
            f"Translate every string of this JSON array from German into {LANGUAGE_NAMES.get(lang, lang)}. "
            f"{self.style} {context} "
            "Keep placeholders like {0} exactly, keep all numbers as digits, and keep names of people and animals unchanged. "
            "Return ONLY a JSON array of strings with exactly the same number of elements in the same order.\n\n"
            + json.dumps(texts, ensure_ascii=False)
        )

    # ---------- own LLM server (OpenAI-compatible) ----------
    def _local(self, texts, lang, context):
        if not self.local_url or not self.local_model:
            raise TranslationError("local_llm_url und local_llm_model müssen gesetzt sein")
        prompt = self._prompt(texts, lang, context)
        # Rough size check (≈ 3 characters per token; the answer is about as long as the input, more for other scripts):
        # too long for the model's context → translate the halves separately.
        if len(texts) > 1 and (len(prompt) / 3) * 2.5 > self.max_context:
            half = len(texts) // 2
            return self._local(texts[:half], lang, context) + self._local(texts[half:], lang, context)
        url = self.local_url
        if not url.endswith("/chat/completions"):
            url += "/chat/completions" if url.endswith(("/v1", "/api")) else "/v1/chat/completions"
        headers = {"Content-Type": "application/json"}
        if self.local_token:
            headers["Authorization"] = f"Bearer {self.local_token}"
        request = {"model": self.local_model, "temperature": 0.2, "stream": False,
                   "messages": [{"role": "user", "content": prompt}],
                   # Thinking models (Qwen3 …) are about 5× faster without the thinking phase – translation needs none.
                   "chat_template_kwargs": {"enable_thinking": False}}
        for attempt in range(2):
            data = json.dumps(request).encode()
            try:
                with open_waiting(lambda: urllib.request.Request(url, data=data, headers=headers), 900, "LLM-Server") as r:
                    content = json.load(r)["choices"][0]["message"]["content"] or ""
                return parse_array(content)
            except urllib.error.HTTPError as e:
                if e.code in (400, 422) and attempt == 0:   # server does not know chat_template_kwargs
                    request.pop("chat_template_kwargs")
                    continue
                raise TranslationError(f"LLM-Server antwortet {e.code}: {e.read()[:200].decode(errors='replace')}")
            except (OSError, KeyError, IndexError, TypeError, json.JSONDecodeError) as e:
                raise TranslationError(f"LLM-Server nicht erreichbar oder unerwartete Antwort ({url}): {e}")
        raise TranslationError("LLM-Server: keine Antwort")

    # ---------- DeepL ----------
    def _deepl(self, texts, lang):
        if not self.deepl_key:
            raise TranslationError("DEEPL_KEY fehlt")
        if lang not in DEEPL_CODES:
            raise TranslationError(f"DeepL kann {lang} nicht – bitte Ollama verwenden")
        host = "api-free.deepl.com" if self.deepl_key.endswith(":fx") else "api.deepl.com"
        body = json.dumps({"text": texts, "source_lang": "DE", "target_lang": DEEPL_CODES[lang], "preserve_formatting": True}).encode()
        req = urllib.request.Request(f"https://{host}/v2/translate", data=body,
                                     headers={"Authorization": f"DeepL-Auth-Key {self.deepl_key}", "Content-Type": "application/json"})
        with urllib.request.urlopen(req, timeout=120) as r:
            return [t["text"] for t in json.load(r)["translations"]]

    # ---------- Ollama ----------
    def _ollama(self, texts, lang, context):
        prompt = self._prompt(texts, lang, context)
        body = json.dumps({"model": self.model, "stream": False, "options": {"temperature": 0.2},
                           "messages": [{"role": "user", "content": prompt}]}).encode()
        try:
            with open_waiting(lambda: urllib.request.Request(f"{self.ollama_url}/api/chat", data=body, headers={"Content-Type": "application/json"}),
                              600, "Ollama") as r:
                content = json.load(r)["message"]["content"]
        except OSError as e:
            raise TranslationError(f"Ollama nicht erreichbar ({self.ollama_url}): {e}")
        return parse_array(content)


def open_waiting(make_request, timeout, name):
    """Sends the request. While the server cannot be reached (VPN renewal, PC asleep …) it waits and tries again every
    minute instead of failing – the work just continues when the connection is back. HTTP errors and answers that take
    longer than the timeout still fail (urllib only wraps connection problems in URLError)."""
    since = None
    while True:
        try:
            r = urllib.request.urlopen(make_request(), timeout=timeout)
            if since is not None:
                print(f"    {name} wieder erreichbar (nach {int((time.time() - since) / 60)} Minuten)", flush=True)
            return r
        except urllib.error.HTTPError:
            raise
        except urllib.error.URLError as e:
            if since is None:
                since = time.time()
                print(f"    {name} nicht erreichbar ({e.reason}) – warte, bis die Verbindung wieder da ist …", flush=True)
            time.sleep(60)


def parse_array(content):
    """The JSON array from a model answer (ignores "thinking" blocks and text around it)."""
    content = re.sub(r"<think>.*?</think>", "", content, flags=re.S)
    start, end = content.find("["), content.rfind("]")
    if start < 0 or end < start:
        raise TranslationError("Antwort ist kein JSON-Array")
    try:
        result = json.loads(content[start:end + 1])
    except json.JSONDecodeError as e:
        # Some models use the language's quotation marks („…“, «…») as JSON string delimiters – repair only the
        # delimiters (directly after "[" or "," / before "," or "]"), never quotes inside a text.
        fixed = re.sub(r'([\[,]\s*)[„“”«»‚‘’]', r'\1"', content[start:end + 1])
        fixed = re.sub(r'[“”«»‘’„](\s*[,\]])', r'"\1', fixed)
        try:
            result = json.loads(fixed)
        except json.JSONDecodeError:
            raise TranslationError(f"Antwort ist kein gültiges JSON: {e}")
    if not isinstance(result, list) or not all(isinstance(x, str) for x in result):
        raise TranslationError("Antwort enthält Nicht-Text")
    return result


def check(source, translated):
    if len(source) != len(translated):
        raise TranslationError(f"{len(translated)} statt {len(source)} Texte zurückbekommen")
    for s, t in zip(source, translated):
        if sorted(PLACEHOLDER.findall(s)) != sorted(PLACEHOLDER.findall(t)):
            raise TranslationError(f"Platzhalter verändert: {s!r} → {t!r}")
        if sorted(NUMBER.findall(s)) != sorted(NUMBER.findall(t)):
            raise TranslationError(f"Zahlen verändert: {s!r} → {t!r}")
        if s.strip() and not t.strip():
            raise TranslationError(f"leere Übersetzung für {s!r}")
