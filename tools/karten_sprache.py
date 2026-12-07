#!/usr/bin/env python3
"""Sprachprüfung der Kartentexte: klingen sie natürlich, menschlich und ohne KI-Floskeln?

  python3 tools/karten_sprache.py                 # Bericht als Markdown auf stdout
  python3 tools/karten_sprache.py --out bericht.md
  python3 tools/karten_sprache.py --strict        # Exit 1, wenn es Funde gibt

Prüft die deutschen Texte aus game/data/decks/ und game/data/clubs/ mit:
  1. humanizer-de (github.com/marmbiz/humanizer-de, MIT + CC BY-SA 4.0): Muster-, Register- und Unicode-Linter.
     Installiert mit tools/install-tools.sh bzw. tools\\install-tools.ps1 nach tools/bin/humanizer-de/.
     Die Rhythmus-Messung entfällt, weil Kartentexte absichtlich kurz sind.
  2. Hunspell (de_DE) für Rechtschreibung, mit eigener Wortliste tools/karten_woerter.txt.
  3. Eigenen Regeln nach dem /humanizer-Skill: KI-Wörter, „nicht X, sondern Y“, Gedankenstriche, Ausrufezeichen.
Fehlt ein Werkzeug, steht das im Bericht; der Rest läuft trotzdem.

Die Prüfung ersetzt kein Lesen: Funde sind Verdacht. Ob ein Witz trägt, entscheidet der Papier-Test.
"""
from __future__ import annotations

import argparse
import json
import re
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
DATA = ROOT / "game" / "data"
HUMANIZER = ROOT / "tools" / "bin" / "humanizer-de" / "scripts"
WORDLIST = ROOT / "tools" / "karten_woerter.txt"

# Aus dem /humanizer-Skill (Abschnitt G) und humanizer-de: Wörter, die in KI-Texten gehäuft vorkommen.
KI_WOERTER = [
    "nahtlos", "maßgeblich", "entscheidend", "essenziell", "ganzheitlich", "vielschichtig", "facettenreich",
    "tiefgreifend", "bahnbrechend", "wegweisend", "innovativ", "dynamisch", "umfassend", "maßgeschneidert",
    "Mehrwert", "Herzstück", "Meilenstein", "Eckpfeiler", "Gamechanger", "beleuchten", "unterstreichen",
    "eintauchen", "entfalten", "ermöglichen", "darüber hinaus", "des Weiteren", "zudem", "nicht zuletzt",
    "im Kern", "letztlich", "atemberaubend", "ein Muss", "unvergesslich", "magisch", "episch", "legendär",
]
PARTIKELN = ["ja", "mal", "halt", "eben", "eh", "doch", "wohl", "schon", "eigentlich", "einfach"]
SONDERN = re.compile(r"\bnicht (nur |bloß |einfach )?[^.,;]{1,40},? sondern\b", re.IGNORECASE)


def texte() -> list[tuple[str, str, str]]:
    """(Karten-ID, Feld, Text) für alle deutschen Texte (Format: docs/cards/FORMAT.md)."""
    out = []
    for f in sorted(list((DATA / "decks").glob("*.json")) + list((DATA / "clubs").glob("*.json"))):
        deck = json.loads(f.read_text(encoding="utf-8"))
        for c in deck.get("cards") or deck.get("clubs") or []:  # tags.json hat keine Karten
            for feld, name in (("title", "Titel"), ("name", "Name"), ("text", "Text"), ("rule", "Regel")):
                if isinstance(c.get(feld), dict):
                    out.append((c["id"], name, c[feld].get("de", "")))
            for teil, name in (("ban", "Bann"), ("duty", "Pflicht")):
                if isinstance(c.get(teil), dict):
                    out.append((c["id"], name, c[teil]["text"].get("de", "")))
            for i, cue in enumerate((c.get("emergency") or {}).get("de", []), 1):
                out.append((c["id"], f"Stichwort {i}", cue))
    return out


def humanizer(eintraege, funde, hinweise):
    if not HUMANIZER.exists():
        hinweise.append("humanizer-de fehlt: `bash tools/install-tools.sh` (Windows: `tools\\install-tools.ps1`)")
        return
    # Ein Text pro Absatz; Offsets merken, um Funde den Karten zuzuordnen.
    teile, starts, pos = [], [], 0
    for _, _, t in eintraege:
        starts.append(pos)
        teile.append(t)
        pos += len(t) + 2
    text = "\n\n".join(teile) + "\n"
    with tempfile.NamedTemporaryFile("w", suffix=".md", encoding="utf-8", delete=False) as tmp:
        tmp.write(text)
        datei = tmp.name

    def karte(offset):
        idx = max(i for i, s in enumerate(starts) if s <= offset)
        return eintraege[idx]

    for skript, extra in (("german_pattern_lint.py", ["--mode", "locker"]),
                          ("register_lint.py", ["--mode", "locker", "--expected-address", "du"]),
                          ("unicode_lint.py", [])):
        r = subprocess.run([sys.executable, "-I", str(HUMANIZER / skript), "--file", datei, *extra],
                           capture_output=True, text=True, encoding="utf-8")
        try:
            daten = json.loads(r.stdout)
        except json.JSONDecodeError:
            hinweise.append(f"{skript} lief nicht: {r.stderr.strip()[:200]}")
            continue
        for f in daten.get("findings", []):
            art = f.get("kind", "?")
            # Für Karten nicht aussagekräftig: Jede Karte ist ein eigener kurzer Text. „Sie“ am Satzanfang ist meist
            # das Pronomen (die Linse, die Oma), und die Partikel-Häufung zählt über alle Karten zusammen. Partikel
            # pro Karte prüft eigene_regeln().
            if art in ("mixed_address", "unexpected_sie", "particle_overdose"):
                continue
            for span in f.get("spans", [])[:20]:
                cid, feld, t = karte(span["start"])
                stelle = text[span["start"]:span["end"]]
                funde.append((cid, feld, t, f"humanizer-de {art}: „{stelle}“"))
    Path(datei).unlink(missing_ok=True)


def hunspell(eintraege, funde, hinweise):
    exe = shutil.which("hunspell")
    if not exe:
        hinweise.append("Hunspell fehlt (Linux: `sudo apt-get install hunspell hunspell-de-de`), Rechtschreibung nicht geprüft")
        return
    eigene = {w.strip() for w in WORDLIST.read_text(encoding="utf-8").splitlines()
              if w.strip() and not w.startswith("#")} if WORDLIST.exists() else set()
    for cid, feld, t in eintraege:
        r = subprocess.run([exe, "-d", "de_DE", "-i", "utf-8", "-l"], input=t, capture_output=True,
                           text=True, encoding="utf-8")
        if r.returncode != 0 and not r.stdout:
            hinweise.append(f"Hunspell-Fehler: {r.stderr.strip()[:200]}")
            return
        for wort in r.stdout.split():
            wort = wort.strip(".,:;!?„“")
            if wort and wort not in eigene:
                funde.append((cid, feld, t, f"Rechtschreibung: „{wort}“ unbekannt (sonst in tools/karten_woerter.txt eintragen)"))


def eigene_regeln(eintraege, funde):
    for cid, feld, t in eintraege:
        for w in KI_WOERTER:
            if re.search(r"(?<!\w)" + re.escape(w) + r"(?!\w)", t, re.IGNORECASE):
                funde.append((cid, feld, t, f"KI-Wort „{w}“"))
        if SONDERN.search(t):
            funde.append((cid, feld, t, "„nicht X, sondern Y“: direkt sagen, was gemeint ist"))
        if re.search(r"[—–]| - |--", t):
            funde.append((cid, feld, t, "Gedankenstrich"))
        woerter = re.findall(r"\w+", t.lower())
        if sum(woerter.count(p) for p in PARTIKELN) > 1:
            funde.append((cid, feld, t, "mehr als eine Modalpartikel (humanizer-de: höchstens eine pro Absatz)"))
        if t.count("!") > 1:
            funde.append((cid, feld, t, "mehrere Ausrufezeichen"))


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    ap.add_argument("--out", help="Bericht in diese Datei schreiben")
    ap.add_argument("--strict", action="store_true", help="Exit 1 bei Funden")
    args = ap.parse_args()

    eintraege = texte()
    funde, hinweise = [], []
    eigene_regeln(eintraege, funde)
    humanizer(eintraege, funde, hinweise)
    hunspell(eintraege, funde, hinweise)

    zeilen = ["# Sprachprüfung der Karten", "",
              f"{len(eintraege)} Texte aus {len({e[0] for e in eintraege})} Karten geprüft, {len(funde)} Funde.", ""]
    zeilen += [f"- Hinweis: {h}" for h in hinweise]
    if funde:
        zeilen += ["", "| Karte | Feld | Text | Fund |", "| :--- | :--- | :--- | :--- |"]
        zeilen += [f"| `{c}` | {f} | {t.replace('|', '/')} | {m} |" for c, f, t, m in funde]
    bericht = "\n".join(zeilen) + "\n"
    if args.out:
        Path(args.out).write_text(bericht, encoding="utf-8")
    sys.stdout.write(bericht)
    return 1 if args.strict and funde else 0


if __name__ == "__main__":
    sys.exit(main())
