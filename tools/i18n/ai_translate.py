#!/usr/bin/env python3
"""
Fills MISSING translations of the website / PC texts with a free translator (Ollama locally or DeepL Free).
German source texts are the keys (tools/i18n/keys/*.json, written by extract.py).

  python tools/i18n/extract.py                                   # update the key lists first
  python tools/i18n/ai_translate.py                              # all languages, all catalogs, backend auto
  python tools/i18n/ai_translate.py --lang fr,it --backend ollama --model qwen2.5:14b
  python tools/i18n/check.py                                     # then check completeness and placeholders

Existing translations are never changed. Each file keeps its formatting (indent, order, line endings).
"""
import argparse
import json
import os
import sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
sys.path.insert(0, os.path.join(ROOT, "tools", "ai"))
from translator import LANGUAGE_NAMES, TranslationError, Translator  # noqa: E402

CATALOGS = {"server": "src/PaCo.Server/I18n/server.{}.json", "client": "src/PaCo.Client/I18n/client.{}.json",
            "shared": "src/PaCo.Shared/I18n/shared.{}.json"}
STYLE = ("These are user interface texts of a parental control app: website texts for parents (polite, clear), lock screen "
         "and notification texts for children (friendly, simple, informal 'you'). Use the usual quotation marks of the language.")


def load(path):
    raw = open(path, encoding="utf-8", newline="").read()
    return raw, json.loads(raw)


def save(path, raw, data):
    nl = "\r\n" if "\r\n" in raw else "\n"
    was_sorted = list(json.loads(raw)) == sorted(json.loads(raw))
    second = raw.split(nl)[1] if nl in raw else ""
    indent = len(second) - len(second.lstrip(" ")) or 1
    out = json.dumps(data, ensure_ascii=False, indent=indent, sort_keys=was_sorted).replace("\n", nl)
    open(path, "w", encoding="utf-8", newline="").write(out + (nl if raw.endswith(nl) else ""))


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--lang", help="comma separated language codes (default: all)")
    ap.add_argument("--catalog", choices=list(CATALOGS), action="append")
    ap.add_argument("--backend", default="auto", choices=["auto", "local", "ollama", "deepl"])
    ap.add_argument("--model")
    ap.add_argument("--ollama-url")
    ap.add_argument("--batch", type=int, default=80, help="texts per request (split automatically if too long)")
    a = ap.parse_args()
    tr = Translator(a.backend, a.ollama_url, a.model, style=STYLE)
    langs = a.lang.split(",") if a.lang else [l for l in LANGUAGE_NAMES if l != "de"]
    failed = 0
    for cat in a.catalog or list(CATALOGS):
        keys = json.load(open(os.path.join(ROOT, "tools", "i18n", "keys", f"{cat}.json"), encoding="utf-8"))
        for lang in langs:
            path = os.path.join(ROOT, CATALOGS[cat].format(lang))
            if not os.path.exists(path):
                print(f"  {path} fehlt – übersprungen")
                continue
            raw, data = load(path)
            missing = [k for k in keys if not str(data.get(k, "")).strip()]
            if not missing:
                continue
            print(f"{cat}.{lang}: {len(missing)} fehlen")
            done = 0
            for i in range(0, len(missing), a.batch):
                chunk = missing[i:i + a.batch]
                try:
                    for k, v in zip(chunk, tr.translate(chunk, lang)):
                        data[k] = v
                        done += 1
                except TranslationError as e:
                    # A failed batch is retried text by text, so one bad string does not block the rest.
                    for k in chunk:
                        try:
                            data[k] = tr.translate([k], lang)[0]
                            done += 1
                        except TranslationError as e2:
                            failed += 1
                            print(f"    ✗ {k[:60]!r}: {e2}")
            save(path, raw, data)
            print(f"    ✓ {done} übersetzt")
    print("Fertig." + (f" {failed} Texte nicht übersetzt – bitte erneut starten oder von Hand ergänzen." if failed else ""))
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
