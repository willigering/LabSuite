#!/usr/bin/env python3
"""Vergleicht die Aufgabenkataloge der Labs und findet übersetzte oder fast gleiche Aufgaben.

Aufruf:
  python katalogvergleich.py "C#=../SharpLab/src/CSharpLernen.Engine/Inhalte" "Python=../PythonLab/src/PythonLab.Engine/Inhalte" \
      --bericht bericht.md

Drei Merkmale, jedes für sich ein Treffer:
  titel     gleicher Titel
  ausgabe   gleiche Eingaben und gleiche erwartete Ausgaben (typisch für reine Übersetzungen)
  text      sehr ähnliche Aufgabenstellung (Kosinus-Ähnlichkeit der Wörter)
Die Quellkataloge werden nur gelesen.
"""
import argparse
import collections
import itertools
import json
import math
import os
import re
import sys

SCHWELLE = 0.80
# Kurze Ausgaben wie "5" oder "Ja" kommen zufällig doppelt vor und zählen nicht.
MIN_AUSGABE = 12


def laden(name, ordner):
    aufgaben = []
    for datei, art in (("Lektionen.json", "Lektion"), ("FreieAufgaben.json", "frei")):
        pfad = os.path.join(ordner, datei)
        if not os.path.exists(pfad):
            sys.exit(f"{name}: {pfad} fehlt")
        with open(pfad, encoding="utf-8-sig") as f:
            daten = json.load(f)
        gruppen = daten["lessons"] if art == "Lektion" else daten["levels"]
        for gruppe in gruppen:
            for a in gruppe["exercises"]:
                aufgaben.append({"lab": name, "art": art, "id": a["id"], "titel": a.get("title", ""),
                                 "text": a.get("task", ""), "tests": a.get("tests", [])})
    return aufgaben


def woerter(text):
    return collections.Counter(re.findall(r"[a-zäöüß]{3,}", text.lower()))


def kosinus(a, b):
    if not a or not b:
        return 0.0
    oben = sum(a[w] * b[w] for w in a.keys() & b.keys())
    return oben / math.sqrt(sum(v * v for v in a.values()) * sum(v * v for v in b.values()))


def signatur(aufgabe):
    paare = []
    for t in aufgabe["tests"]:
        aus = "\n".join(z.rstrip() for z in str(t.get("expected", "")).strip().splitlines())
        paare.append((tuple(str(e) for e in t.get("input", [])), aus))
    if sum(len(a) for _, a in paare) < MIN_AUSGABE:
        return None
    return tuple(sorted(paare))


def vergleichen(kataloge):
    for a in itertools.chain(*kataloge):
        a["_w"], a["_s"] = woerter(a["text"]), signatur(a)
    for links, rechts in itertools.combinations(kataloge, 2):
        for x in links:
            for y in rechts:
                gruende = []
                if x["titel"].strip().lower() == y["titel"].strip().lower():
                    gruende.append("titel")
                if x["_s"] is not None and x["_s"] == y["_s"]:
                    gruende.append("ausgabe")
                wert = kosinus(x["_w"], y["_w"])
                if wert >= SCHWELLE:
                    gruende.append("text")
                if gruende:
                    yield x, y, gruende, wert


def main(argv=None):
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("labs", nargs="+", help="Name=Ordner mit Lektionen.json und FreieAufgaben.json")
    p.add_argument("--bericht", help="Trefferliste als Markdown schreiben")
    p.add_argument("--hoechstens", type=int, help="Fehlercode 1, wenn mehr Aufgabenpaare gefunden werden")
    args = p.parse_args(argv)
    kataloge = [laden(*eintrag.split("=", 1)) for eintrag in args.labs]
    treffer = list(vergleichen(kataloge))
    zeilen = ["# Aufgabenvergleich", ""]
    for k in kataloge:
        zeilen.append(f"- {k[0]['lab']}: {len(k)} Aufgaben, davon {sum(a['art'] == 'frei' for a in k)} frei")
    zeilen += ["", "| Paar | Treffer | davon Titel | davon Ausgabe | davon Text | betroffene Aufgaben |", "|---|---|---|---|---|---|"]
    nach_paar = collections.defaultdict(list)
    for t in treffer:
        nach_paar[(t[0]["lab"], t[1]["lab"])].append(t)
    for (a, b), liste in nach_paar.items():
        je = collections.Counter(g for t in liste for g in t[2])
        betroffen = f"{len({t[0]['id'] for t in liste})} {a} / {len({t[1]['id'] for t in liste})} {b}"
        zeilen.append(f"| {a} – {b} | {len(liste)} | {je['titel']} | {je['ausgabe']} | {je['text']} | {betroffen} |")
    kopf = "\n".join(zeilen)
    print(kopf)
    if args.bericht:
        details = ["", "## Alle Treffer", ""]
        details += [f"- {x['lab']} `{x['id']}` „{x['titel']}“ ↔ {y['lab']} `{y['id']}` „{y['titel']}“: {', '.join(g)} (Text {w:.2f})"
                    for x, y, g, w in treffer]
        with open(args.bericht, "w", encoding="utf-8", newline="\n") as f:
            f.write(kopf + "\n" + "\n".join(details) + "\n")
    return 1 if args.hoechstens is not None and len(treffer) > args.hoechstens else 0


if __name__ == "__main__":
    sys.exit(main())
