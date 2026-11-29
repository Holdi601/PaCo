#!/usr/bin/env python3
"""
Lets the free/local translator work around the clock, without anybody watching:

  cd H:\\projects\\PaCo
  python tools/ai/run_all.py                 # runs until stopped (Ctrl+C); restart any time – it continues

Every round:
  1. missing website/PC texts in all languages              (tools/i18n/ai_translate.py)
  2. the documentation in English, then the other languages   (tools/ai/translate_docs.py)
  3. the exercise bank: first 5 exercises per topic and level in every language, then 10, then 20
     (tools/exercises/build_bank.py) – so every language gets a usable bank early
Then it waits an hour and starts again (new texts after code changes are picked up).
Output: tools/ai/run_all.log (also on screen). The results are normal files in the repo – commit them when you like.
Each step runs as its own process: one failing language does not stop the others.
"""
import os
import subprocess
import sys
import time
from datetime import datetime

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
sys.path.insert(0, os.path.join(ROOT, "tools", "ai"))
from translator import LANGUAGE_NAMES  # noqa: E402

LOG = os.path.join(ROOT, "tools", "ai", "run_all.log")
# Most requested first; the rest in catalog order.
FIRST = ["en", "fr", "es", "it", "nl", "pl", "tr", "uk", "ru", "pt"]
LANGS = FIRST + [l for l in LANGUAGE_NAMES if l not in FIRST and l != "de"]


def log(text):
    line = f"{datetime.now():%Y-%m-%d %H:%M:%S} {text}"
    print(line, flush=True)
    with open(LOG, "a", encoding="utf-8") as f:
        f.write(line + "\n")


def run(*args):
    log("▶ " + " ".join(args))
    p = subprocess.Popen([sys.executable, "-X", "utf8", *args], cwd=ROOT, stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                         text=True, encoding="utf-8", errors="replace")
    for line in p.stdout:
        line = line.rstrip()
        if line:
            log("   " + line)
    p.wait()
    if p.returncode:
        log(f"   (Ende mit Code {p.returncode})")


def main():
    if not os.environ.get("local_llm_url") and not os.environ.get("DEEPL_KEY"):
        log("Hinweis: local_llm_url ist nicht gesetzt – es wird Ollama auf localhost versucht.")
    while True:
        run("tools/i18n/extract.py")
        run("tools/i18n/ai_translate.py")
        run("tools/ai/translate_docs.py", "--lang", "en")
        for per_level in (5, 10, 20):
            for lang in LANGS:
                run("tools/exercises/build_bank.py", "--lang", lang, "--per-level", str(per_level))
            if per_level == 5:
                run("tools/ai/translate_docs.py", "--lang", ",".join(l for l in LANGS if l != "en"))
        log("Runde fertig – nächste in einer Stunde.")
        time.sleep(3600)


if __name__ == "__main__":
    try:
        main()
    except KeyboardInterrupt:
        log("Angehalten.")
