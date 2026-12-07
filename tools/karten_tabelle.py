#!/usr/bin/env python3
"""Kartendaten als Tabelle oder Lesefassung (Umsetzungsplan 0P.3, Papier-Test und Textprüfung).

    python3 tools/karten_tabelle.py                        # Markdown, Deutsch, auf stdout
    python3 tools/karten_tabelle.py --lang en --out x.md   # Englisch in eine Datei
    python3 tools/karten_tabelle.py --format csv --out karten.csv   # alle Felder, DE und EN, für Tabellen
    python3 tools/karten_tabelle.py --format prosa --lang de        # nur die Sätze, eine Zeile je Text

"prosa" ist die Eingabe für humanizer-de (scripts/humanizer_audit.py --file ... --mode locker) und für die
Humanizer-Durchsicht der englischen Texte, siehe docs/cards/SCHREIBEN.md.
"""
from __future__ import annotations

import argparse
import csv
import io
import json
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
DATA = ROOT / "game" / "data"
DECKS = ["roles", "excuses", "secret_goals", "bouncer_orders", "jokers"]
TITEL = {
    "roles": ("Rollenkarten", "Role cards"),
    "excuses": ("Ausredekarten", "Excuse cards"),
    "secret_goals": ("Geheimziele", "Secret goals"),
    "bouncer_orders": ("Türsteher-Aufträge", "Bouncer orders"),
    "jokers": ("Joker und Chaos", "Jokers and chaos cards"),
    "clubs": ("Clubs", "Clubs"),
}


def lade(data: Path) -> dict[str, list[dict]]:
    karten = {}
    for name in DECKS:
        with (data / "decks" / f"{name}.json").open(encoding="utf-8") as f:
            karten[name] = json.load(f)["cards"]
    with (data / "clubs" / "clubs.json").open(encoding="utf-8") as f:
        karten["clubs"] = json.load(f)["clubs"]
    return karten


def zeilen(karten: dict[str, list[dict]], lang: str):
    """Liefert (Deck, ID, Feld, Text) für alle Texte einer Sprache."""
    for k in karten["roles"]:
        yield "roles", k["id"], "Rolle", k["text"][lang]
    for k in karten["excuses"]:
        yield "excuses", k["id"], "Ausrede", k["text"][lang]
        for n, s in enumerate(k["emergency"][lang], 1):
            yield "excuses", k["id"], f"Notfall {n}", s
    for k in karten["secret_goals"]:
        yield "secret_goals", k["id"], "Ziel", k["text"][lang]
    for k in karten["bouncer_orders"]:
        yield "bouncer_orders", k["id"], "Bann", k["ban"]["text"][lang]
        yield "bouncer_orders", k["id"], "Pflicht", k["duty"]["text"][lang]
    for k in karten["jokers"]:
        yield "jokers", k["id"], "Titel", k["title"][lang]
        yield "jokers", k["id"], "Text", k["text"][lang]
    for k in karten["clubs"]:
        yield "clubs", k["id"], "Name", k["name"][lang]
        yield "clubs", k["id"], "Regel", k["rule"][lang]


def markdown(karten: dict[str, list[dict]], lang: str) -> str:
    i = 0 if lang == "de" else 1
    out = io.StringIO()
    out.write(f"# {'Startdeck' if lang == 'de' else 'Starter deck'} ({lang})\n\n")
    for name in DECKS + ["clubs"]:
        out.write(f"## {TITEL[name][i]} ({len(karten[name])})\n\n")
        for k in karten[name]:
            if name == "roles":
                tags = ", ".join(k["tags"]) or "–"
                out.write(f"- **{k['text'][lang]}** · Tags: {tags}{'' if k['stream_safe'] else ' · nicht stream-safe'}\n")
            elif name == "excuses":
                stich = " · ".join(f"{n}. {s}" for n, s in enumerate(k["emergency"][lang], 1))
                out.write(f"- **{k['text'][lang]}**{'' if k['stream_safe'] else ' (nicht stream-safe)'}  \n  {stich}\n")
            elif name == "secret_goals":
                out.write(f"- {k['text'][lang]}\n")
            elif name == "bouncer_orders":
                def regel(r: dict) -> str:
                    pruef = f"Tag {r['tag']}" if r["check"] == "tag" else "Gruppe prüft"
                    return f"{r['text'][lang]} ({pruef})"
                out.write(f"- Bann: {regel(k['ban'])}  \n  Pflicht: {regel(k['duty'])}\n")
            elif name == "jokers":
                out.write(f"- **{k['title'][lang]}:** {k['text'][lang]}\n")
            else:
                out.write(f"- **{k['name'][lang]}:** {k['rule'][lang]}\n")
        out.write("\n")
    return out.getvalue()


def prosa(karten: dict[str, list[dict]], lang: str) -> str:
    # Eine Zeile je Text, Leerzeile dazwischen: jeder Text ist ein eigener Absatz für die Rhythmus-Messung
    return "\n\n".join(text for _, _, _, text in zeilen(karten, lang)) + "\n"


def tabelle(karten: dict[str, list[dict]]) -> str:
    out = io.StringIO()
    w = csv.writer(out, lineterminator="\n")
    w.writerow(["deck", "id", "feld", "de", "en"])
    for (deck, kid, feld, de), (_, _, _, en) in zip(zeilen(karten, "de"), zeilen(karten, "en")):
        w.writerow([deck, kid, feld, de, en])
    return out.getvalue()


def main(argv: list[str] | None = None) -> int:
    p = argparse.ArgumentParser(description="Kartendaten als Markdown, CSV oder Fließtext ausgeben.")
    p.add_argument("--data", type=Path, default=DATA)
    p.add_argument("--lang", choices=["de", "en"], default="de")
    p.add_argument("--format", choices=["md", "csv", "prosa"], default="md")
    p.add_argument("--out", type=Path)
    args = p.parse_args(argv)

    karten = lade(args.data)
    if args.format == "md":
        text = markdown(karten, args.lang)
    elif args.format == "csv":
        text = tabelle(karten)
    else:
        text = prosa(karten, args.lang)
    if args.out:
        args.out.write_text(text, encoding="utf-8", newline="\n")
    else:
        if hasattr(sys.stdout, "reconfigure"):
            sys.stdout.reconfigure(encoding="utf-8")
        sys.stdout.write(text)
    return 0


if __name__ == "__main__":
    sys.exit(main())
