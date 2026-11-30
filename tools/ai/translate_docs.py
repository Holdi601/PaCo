#!/usr/bin/env python3
"""
Translates the German documentation (README, docs/*.md, deploy/easy/LIESMICH.md) into other languages with the free
translator (tools/ai/translator.py – your own LLM, Ollama or DeepL). Output: docs/{lang}/*.md.

  python tools/ai/translate_docs.py --lang en

Code blocks and inline code are not translated, relative links are adjusted to the new folder. A file is only
translated again when its German source changed (source hash in the first line of the translation).
"""
import argparse
import hashlib
import os
import re
import sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
sys.path.insert(0, os.path.join(ROOT, "tools", "ai"))
from translator import LANGUAGE_NAMES, TranslationError, Translator  # noqa: E402

# source (relative to the repo) → file name in docs/{lang}/
SOURCES = {"README.md": "README.md", "deploy/easy/LIESMICH.md": "easy-setup.md"}
SOURCES.update({f"docs/{f}": f for f in sorted(os.listdir(os.path.join(ROOT, "docs"))) if f.endswith(".md")})
STYLE = ("This is Markdown documentation of PaCo, a self-hosted parental control app. Keep all Markdown syntax, "
         "link targets (the part in parentheses), HTML, `inline code`, product names and placeholders unchanged; "
         "translate only the visible text. Address the reader informally if the language has that distinction.")
LINK = re.compile(r"(\]\()([^)#\s]+)([^)]*\))")


def blocks(text):
    """Paragraph blocks; fenced code blocks are kept whole and marked as not to translate."""
    out, cur, fence = [], [], False
    for line in text.split("\n"):
        if line.strip().startswith("```"):
            if not fence and cur:
                out.append(("\n".join(cur), True)); cur = []
            cur.append(line)
            fence = not fence
            if not fence:
                out.append(("\n".join(cur), False)); cur = []
            continue
        if not fence and not line.strip():
            if cur:
                out.append(("\n".join(cur), True)); cur = []
            out.append(("", False))
            continue
        cur.append(line)
    if cur:
        out.append(("\n".join(cur), not fence))
    return out


def relink(text, src_dir, out_dir, lang):
    """Relative links: to translated files → the translation, otherwise re-based to the new folder."""
    def fix(m):
        target = m.group(2)
        if re.match(r"^[a-z]+:", target) or target.startswith("/"):
            return m.group(0)
        full = os.path.normpath(os.path.join(src_dir, target))
        rel_src = os.path.relpath(full, ROOT).replace("\\", "/")
        if rel_src in SOURCES:
            return m.group(1) + SOURCES[rel_src] + m.group(3)
        return m.group(1) + os.path.relpath(full, out_dir).replace("\\", "/") + m.group(3)
    return LINK.sub(fix, text)


def translate_file(tr, src, name, lang, max_chars):
    path = os.path.join(ROOT, src)
    text = open(path, encoding="utf-8").read().replace("\r\n", "\n")
    digest = hashlib.sha256(text.encode()).hexdigest()[:16]
    out_dir = os.path.join(ROOT, "docs", lang)
    out = os.path.join(out_dir, name)
    marker = f"<!-- translated from {src} @ {digest} – edit the German source, not this file -->"
    if os.path.exists(out) and open(out, encoding="utf-8").readline().strip() == marker:
        return "aktuell"
    parts = blocks(text)
    todo = [i for i, (t, translate) in enumerate(parts) if translate]
    result = [t for t, _ in parts]
    kept = 0
    i = 0
    while i < len(todo):   # chunks of whole paragraphs, one request each
        chunk, size = [], 0
        while i < len(todo) and (not chunk or size + len(parts[todo[i]][0]) < max_chars):
            chunk.append(todo[i]); size += len(parts[todo[i]][0]); i += 1
        texts = [parts[k][0] for k in chunk]
        try:
            done = tr.translate(texts, lang, STYLE)
        except TranslationError:
            done = []
            for t in texts:   # one by one; a paragraph that fails the checks stays German
                try:
                    done.append(tr.translate([t], lang, STYLE)[0])
                except TranslationError:
                    done.append(t); kept += 1
        for k, t in zip(chunk, done):
            result[k] = t
    os.makedirs(out_dir, exist_ok=True)
    body = relink("\n".join(result), os.path.dirname(path), out_dir, lang)
    with open(out, "w", encoding="utf-8", newline="\n") as f:
        f.write(marker + "\n\n" + body.rstrip("\n") + "\n")
    return f"übersetzt ({kept} Absätze auf Deutsch geblieben)" if kept else "übersetzt"


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--lang", default="en", help="comma separated language codes")
    ap.add_argument("--backend", default="auto", choices=["auto", "local", "ollama", "deepl"])
    ap.add_argument("--chunk", type=int, default=6000, help="characters per request")
    a = ap.parse_args()
    tr = Translator(a.backend)
    for lang in a.lang.split(","):
        if lang == "de" or lang not in LANGUAGE_NAMES:
            continue
        for src, name in SOURCES.items():
            print(f"{lang} {src}: {translate_file(tr, src, name, lang, a.chunk)}", flush=True)
    return 0


if __name__ == "__main__":
    sys.exit(main())
