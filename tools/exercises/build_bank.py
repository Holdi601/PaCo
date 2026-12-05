#!/usr/bin/env python3
"""
Builds the exercise bank for languages without their own generators: German exercises (reading, maths) are generated,
translated with a free translator (Ollama locally or DeepL Free, see tools/ai/translator.py) and checked.
Only exercises that pass all checks are kept, so the solution is still known for every question.

  python tools/exercises/build_bank.py --lang fr                    # 20 exercises per topic and level
  python tools/exercises/build_bank.py --lang fr,it,en --per-level 40 --backend ollama --model qwen2.5:14b

Output: src/PaCo.Server/ExerciseBank/{lang}.json (shipped with the server). Running it again only adds what is
missing (existing exercises keep their ids, so the statistics and "already solved" lists stay valid).
A server can also read extra banks from {DataDir}/exercise-bank/{lang}.json without a new release.

Checks per exercise: same number of texts, numbers and placeholders unchanged, answer options still distinct,
typed answers (reading, level 9+) still found in the translated text. Choice answers are mapped by option position;
number and clock answers are not translated at all.
"""
import argparse
import json
import os
import subprocess
import sys
from datetime import datetime, timezone

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
sys.path.insert(0, os.path.join(ROOT, "tools", "ai"))
from translator import LANGUAGE_NAMES, TranslationError, Translator  # noqa: E402

# The translatable generators (ExerciseCatalog: Translatable = true).
TOPICS = ["de.lesen.geschichte", "de.lesen.sachtext", "de.mathe.plusminus", "de.mathe.malgeteilt", "de.mathe.folgen",
          "de.mathe.stellenwert", "de.mathe.geld", "de.mathe.uhrzeit", "de.mathe.sachaufgaben",
          # Klasse 5–10
          "de.mathe.brueche", "de.mathe.dezimalzahlen", "de.mathe.ganzezahlen", "de.mathe.prozent", "de.mathe.gleichungen",
          "de.mathe.potenzen", "de.mathe.linearefunktionen", "de.mathe.gleichungssysteme", "de.mathe.quadratisch",
          "de.mathe.flaechen", "de.mathe.pythagoras", "de.mathe.wahrscheinlichkeit",
          # Oberstufe
          "de.mathe.ableitung", "de.mathe.integral", "de.mathe.exponential", "de.mathe.vektoren", "de.mathe.stochastik",
          # Naturwissenschaften
          "de.physik.formeln", "de.chemie.rechnen"]
CONTEXT = ("These are exercises for primary school children (age 6-10): a short reading text or a maths task with questions. "
           "Use simple child-friendly language, translate consistently (the same German word always the same way), "
           "write money and clock times the usual way of the language but keep every number.")


def export(topic, level, count, first_seed):
    out = subprocess.run(["dotnet", "run", os.path.join(ROOT, "tools", "exercises", "export.cs"), "--",
                          topic, str(level), str(count), str(first_seed)],
                         capture_output=True, check=True, cwd=ROOT)
    return json.loads(out.stdout.decode("utf-8"))


def texts_of(ex):
    """All strings to translate, in a fixed order (title, instruction, passage, then per question prompt/options/answer)."""
    t = [ex["title"], ex["instruction"]]
    if ex.get("passage"):
        t.append(ex["passage"])
    for q in ex["questions"]:
        t.append(q["prompt"])
        if q["kind"] == "Choice":
            t.extend(q["options"])
        elif q["kind"] == "Text":
            t.append(q["answer"])
    return t


def rebuild(ex, tr):
    """Puts the translated strings back in the same order; raises TranslationError if a check fails."""
    it = iter(tr)
    out = dict(ex, title=next(it), instruction=next(it))
    if ex.get("passage"):
        out["passage"] = next(it)
    questions = []
    for q in ex["questions"]:
        nq = dict(q, prompt=next(it))
        if q["kind"] == "Choice":
            opts = [next(it) for _ in q["options"]]
            if len({o.strip().casefold() for o in opts}) != len(opts):
                raise TranslationError(f"Antworten nach Übersetzung nicht mehr verschieden: {opts}")
            if q.get("inline"):   # the words of one sentence: translated one by one they no longer form the sentence
                raise TranslationError("Satz-Wörter (inline) lassen sich nicht einzeln übersetzen")
            nq["options"] = opts
            if q.get("multiple"):   # several right options, one per line
                nq["answer"] = "\n".join(opts[q["options"].index(a)] for a in q["answer"].split("\n") if a)
            else:
                nq["answer"] = opts[q["options"].index(q["answer"])]
        elif q["kind"] == "Text":
            nq["answer"] = next(it).strip().strip(".!\"'«»„“”")
            if out.get("passage") and nq["answer"].casefold() not in out["passage"].casefold():
                raise TranslationError(f"Antwort {nq['answer']!r} steht nicht im übersetzten Text")
        questions.append(nq)
    out["questions"] = questions
    return out


def translate_batch(tr, batch, lang):
    """Several exercises in ONE request (texts + shared context); yields (exercise, translated, error).
    If the whole batch fails the checks, its exercises are translated one by one, so only faulty ones are lost."""
    parts = [texts_of(ex) for ex in batch]
    failure = None
    try:
        flat = tr.translate([t for p in parts for t in p], lang, CONTEXT)
    except TranslationError as e:
        if len(batch) == 1:
            flat, failure = None, str(e)
        else:
            for ex in batch:
                yield from translate_batch(tr, [ex], lang)
            return
    pos = 0
    for ex, p in zip(batch, parts):
        try:
            if flat is None:
                raise TranslationError(failure)
            yield ex, rebuild(ex, flat[pos:pos + len(p)]), None
        except TranslationError as e:
            yield ex, None, str(e)
        pos += len(p)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--lang", required=True, help="comma separated language codes, e.g. fr,it")
    ap.add_argument("--topic", action="append", help="only these generator ids (default: all translatable)")
    ap.add_argument("--levels", default="1-10")
    ap.add_argument("--per-level", type=int, default=20)
    ap.add_argument("--batch", type=int, default=8, help="exercises per request (split automatically if too long)")
    ap.add_argument("--backend", default="auto", choices=["auto", "local", "ollama", "deepl"])
    ap.add_argument("--model")
    ap.add_argument("--ollama-url")
    ap.add_argument("--out", default=os.path.join(ROOT, "src", "PaCo.Server", "ExerciseBank"))
    a = ap.parse_args()
    lo, hi = (int(x) for x in a.levels.split("-")) if "-" in a.levels else (int(a.levels),) * 2
    tr = Translator(a.backend, a.ollama_url, a.model)
    os.makedirs(a.out, exist_ok=True)
    for lang in a.lang.split(","):
        if lang == "de" or lang not in LANGUAGE_NAMES:
            print(f"{lang}: übersprungen")
            continue
        path = os.path.join(a.out, f"{lang}.json")
        bank = json.load(open(path, encoding="utf-8")) if os.path.exists(path) else {"language": lang, "items": []}
        have = {i["id"] for i in bank["items"]}
        rejected = 0
        for topic in a.topic or TOPICS:
            for level in range(lo, hi + 1):
                mine = [i for i in bank["items"] if i["exercise"]["topicId"] == topic and i["exercise"]["level"] == level]
                need = a.per_level - len(mine)
                if need <= 0:
                    continue
                # Seeds far apart per level; try twice as many as needed because some translations fail the checks.
                seed0 = level * 100000 + 1 + max([i["exercise"]["seed"] % 100000 for i in mine], default=0)
                candidates = export(topic, level, need * 2, seed0)
                added = 0
                queue = [ex for ex in candidates if f"{lang}:{topic}:{level}:{ex['seed']}" not in have]
                while queue and added < need:
                    batch, queue = queue[:min(a.batch, need - added)], queue[min(a.batch, need - added):]
                    for ex, item, error in translate_batch(tr, batch, lang):
                        if error:
                            rejected += 1
                            print(f"    ✗ {topic} {level}/{ex['seed']}: {error[:120]}")
                            continue
                        bank_id = f"{lang}:{topic}:{level}:{ex['seed']}"
                        bank["items"].append({"id": bank_id, "exercise": item})
                        have.add(bank_id)
                        added += 1
                print(f"{lang} {topic} Stufe {level}: +{added}")
                bank["updated"] = datetime.now(timezone.utc).isoformat(timespec="seconds")
                with open(path, "w", encoding="utf-8", newline="\n") as f:   # saved after every step – can be stopped any time
                    json.dump(bank, f, ensure_ascii=False, indent=1)
                    f.write("\n")
        print(f"{lang}: {len(bank['items'])} Übungen in {path}, {rejected} verworfen")
    return 0


if __name__ == "__main__":
    sys.exit(main())
