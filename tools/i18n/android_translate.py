#!/usr/bin/env python3
"""
Fills MISSING translations of the Android apps' string resources (res/values-xx/strings.xml) with the same translator
as the website (local LLM / Ollama / DeepL Free). Source = the German resources (values-de); English (values) is
written by hand and only filled where something is missing. Existing translations are never changed.

  python tools/i18n/android_translate.py                       # all apps, all languages
  python tools/i18n/android_translate.py --lang fr,ja --app android/parent/src/main/res
"""
import argparse
import os
import re
import sys
import xml.etree.ElementTree as ET

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
sys.path.insert(0, os.path.join(ROOT, "tools", "ai"))
from translator import LANGUAGE_NAMES, TranslationError, Translator  # noqa: E402

APPS = ["android/parent/src/main/res"]
STYLE = ("These are texts of a parental control app on a parent's Android phone: short, clear, polite. Keep Android "
         "placeholders like %1$s and %1$d exactly. Use the usual quotation marks of the language.")
TOOLS_NS = "http://schemas.android.com/tools"

# Plural forms Android expects beyond one/other (CLDR), with an example number that falls into that form.
# None = the form only covers decimals (never shown for counts) → the "other" text is used.
EXTRA_PLURALS = {
    "bs": {"few": 2}, "hr": {"few": 2}, "sr": {"few": 2}, "ro": {"few": 2},
    "cs": {"few": 2, "many": None}, "sk": {"few": 2, "many": None}, "lt": {"few": 2, "many": None},
    "pl": {"few": 2, "many": 5}, "ru": {"few": 2, "many": 5}, "uk": {"few": 2, "many": 5},
    "sl": {"two": 2, "few": 3}, "lv": {"zero": 10},
    "ga": {"two": 2, "few": 3, "many": 7}, "mt": {"two": 2, "few": 3, "many": 11},
    "ca": {"many": None}, "es": {"many": None}, "fr": {"many": None}, "it": {"many": None}, "pt": {"many": None},
}
PLACEHOLDER = re.compile(r"%(\d+\$)?d")


def folder(lang):
    """Android resource folder for a PaCo language code."""
    if lang == "en":
        return "values"
    if "-" in lang:  # zh-Hans / zh-Hant → BCP-47 qualifier
        base, script = lang.split("-", 1)
        return f"values-b+{base}+{script}"
    return f"values-{lang}"


def unescape(s):
    return re.sub(r"\\(.)", lambda m: {"n": "\n", "t": "\t"}.get(m.group(1), m.group(1)), s or "")


def escape(s):
    s = s.replace("\\", "\\\\").replace("'", "\\'").replace('"', '\\"').replace("\n", "\\n")
    return "\\" + s if s[:1] in ("@", "?") else s


def read(path):
    """name → text for <string>, name → {quantity: text} for <plurals>; only translatable entries."""
    out = {}
    if not os.path.exists(path):
        return out
    for e in ET.parse(path).getroot():
        if e.get("translatable") == "false":
            continue
        if e.tag == "string":
            out[e.get("name")] = unescape(e.text)
        elif e.tag == "plurals":
            out[e.get("name")] = {i.get("quantity"): unescape(i.text) for i in e.findall("item")}
    return out


def write(path, data, order):
    ET.register_namespace("tools", TOOLS_NS)
    root = ET.Element("resources")
    for name in order:
        if name not in data:
            continue
        v = data[name]
        if isinstance(v, dict):
            p = ET.SubElement(root, "plurals", name=name)
            for q, t in v.items():
                ET.SubElement(p, "item", quantity=q).text = escape(t)
        else:
            ET.SubElement(root, "string", name=name).text = escape(v)
    ET.indent(root, "    ")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write('<?xml version="1.0" encoding="utf-8"?>\n<!-- Translated automatically from values-de; corrections welcome. -->\n')
        f.write(ET.tostring(root, encoding="unicode") + "\n")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--lang", help="comma separated language codes (default: all)")
    ap.add_argument("--app", action="append", help="res folder (default: all PaCo Android apps)")
    ap.add_argument("--backend", default="auto", choices=["auto", "local", "ollama", "deepl"])
    ap.add_argument("--model")
    ap.add_argument("--ollama-url")
    a = ap.parse_args()
    tr = Translator(a.backend, a.ollama_url, a.model, style=STYLE)
    langs = a.lang.split(",") if a.lang else [l for l in LANGUAGE_NAMES if l != "de"]
    failed = 0
    for res in a.app or APPS:
        src = read(os.path.join(ROOT, res, "values-de", "strings.xml"))
        order = list(src)
        for lang in langs:
            path = os.path.join(ROOT, res, folder(lang), "strings.xml")
            have = read(path)
            texts = []  # (name, quantity or None, german)
            for name, v in src.items():
                if isinstance(v, dict):
                    got = have.get(name) if isinstance(have.get(name), dict) else {}
                    # "one" is translated with the number 1 (not the placeholder), so the model picks the right form.
                    texts += [(name, q, (t, 1) if q == "one" else t) for q, t in v.items() if not got.get(q, "").strip()]
                    for q, n in EXTRA_PLURALS.get(lang, {}).items():
                        if not got.get(q, "").strip():
                            texts.append((name, q, (v.get("other", ""), n)))
                elif not str(have.get(name, "")).strip():
                    texts.append((name, None, v))
            if not texts:
                continue
            print(f"{res} {lang}: {len(texts)} fehlen")
            data = dict(have)
            for name, q, german in texts:
                sample = None
                if isinstance(german, tuple):  # extra plural form: translate with an example number of that form
                    german, sample = german
                    if sample is None:
                        other = (data.get(name) or {}).get("other") if isinstance(data.get(name), dict) else None
                        if other:
                            data[name][q] = other
                            continue
                        sample = 5
                    m = PLACEHOLDER.search(german)
                    if not m:
                        continue
                    placeholder = m.group(0)
                    german = german.replace(placeholder, str(sample), 1)
                try:
                    t = tr.translate([german], lang)[0]
                except TranslationError as e:
                    failed += 1
                    print(f"    ✗ {name}: {e}")
                    continue
                if sample is not None:
                    if str(sample) not in t:
                        failed += 1
                        print(f"    ✗ {name}/{q}: Beispielzahl fehlt in der Übersetzung")
                        continue
                    t = t.replace(str(sample), placeholder, 1)
                if q is None:
                    data[name] = t
                else:
                    data.setdefault(name, {}) if isinstance(data.get(name), dict) else data.__setitem__(name, {})
                    data[name][q] = t
            if lang == "en":
                print("    (values/strings.xml ist handgeschrieben – fehlende Einträge bitte von Hand ergänzen)")
                continue
            write(path, data, order)
            print(f"    ✓ {len(texts)} übersetzt")
    print("Fertig." + (f" {failed} Texte nicht übersetzt – bitte erneut starten." if failed else ""))
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
