"""
Machine translation with free tools – so translations do not cost Claude tokens.

Backends (choose with --backend, default "auto"):
  ollama  local model, free:   install https://ollama.com, then e.g. `ollama pull qwen2.5:14b`
                               (smaller models such as qwen2.5:7b work, but are weaker for ga/mt/lb/is)
  deepl   DeepL API Free key:  500 000 characters per month, set env DEEPL_KEY (https://www.deepl.com/pro-api)
  auto    DeepL for the languages it supports (if DEEPL_KEY is set), Ollama for the rest

Every result is checked: same number of strings, placeholders like {0} kept, all numbers kept.
"""
import json
import os
import re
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

    def translate(self, texts, lang, context=""):
        """German strings → target language, same order. Raises TranslationError if the result fails the checks."""
        if not texts:
            return []
        use_deepl = self.backend == "deepl" or (self.backend == "auto" and self.deepl_key and lang in DEEPL_CODES)
        out = self._deepl(texts, lang) if use_deepl else self._ollama(texts, lang, context)
        check(texts, out)
        return out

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
        prompt = (
            f"Translate every string of this JSON array from German into {LANGUAGE_NAMES.get(lang, lang)}. "
            f"{self.style} {context} "
            "Keep placeholders like {0} exactly, keep all numbers as digits, and keep names of people and animals unchanged. "
            "Return ONLY a JSON array of strings with exactly the same number of elements in the same order.\n\n"
            + json.dumps(texts, ensure_ascii=False)
        )
        body = json.dumps({"model": self.model, "stream": False, "options": {"temperature": 0.2},
                           "messages": [{"role": "user", "content": prompt}]}).encode()
        req = urllib.request.Request(f"{self.ollama_url}/api/chat", data=body, headers={"Content-Type": "application/json"})
        try:
            with urllib.request.urlopen(req, timeout=600) as r:
                content = json.load(r)["message"]["content"]
        except OSError as e:
            raise TranslationError(f"Ollama nicht erreichbar ({self.ollama_url}): {e}")
        start, end = content.find("["), content.rfind("]")
        if start < 0 or end < start:
            raise TranslationError("Antwort ist kein JSON-Array")
        try:
            result = json.loads(content[start:end + 1])
        except json.JSONDecodeError as e:
            raise TranslationError(f"Antwort ist kein gültiges JSON: {e}")
        if not all(isinstance(x, str) for x in result):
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
