#!/usr/bin/env python3
"""Papier-Test (Umsetzungsplan 0P.3): Karten zum Ausdrucken und ausgeteilte Partien für Discord.

  python3 tools/karten_druck.py                        # build/papiertest/karten.html (alle Karten, A4, 3×3)
  python3 tools/karten_druck.py --spieler 5 --seed 7   # zusätzlich build/papiertest/partie-5-7.md

Die Karten kommen aus game/data/decks/ und game/data/clubs/. Ausgeteilt wird nach Konzept 3 und 6.2:
Rundenzahl = Spieler (ab 6 Spielern „Kurze Nacht“ mit höchstens 5 Runden, E-01), Akte wie core/Match/NightPlan,
Club wechselt jede Runde unter den 5 Start-Clubs aus E-07 (E-05), Aufträge, die der Club ausschließt, fallen weg.
Kartenformat: docs/cards/FORMAT.md.
In der Partie-Datei steht pro Runde, was die Spielleitung wem per Direktnachricht schickt.
Spielleiter-Bogen mit Ablauf und Punkte-Zettel: docs/cards/PAPIERTEST.md.
"""
from __future__ import annotations

import argparse
import html
import json
import random
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
DATA = ROOT / "game" / "data"
OUT = ROOT / "build" / "papiertest"
LANG = "de"

DECKS = [
    ("roles", "Rolle", "#e0457b", "offen"),
    ("excuses", "Ausrede", "#f2a33a", "offen"),
    ("secret_goals", "Geheimziel", "#3fa36b", "nur für dich"),
    ("bouncer_orders", "Auftrag", "#2f6fd6", "nur Türsteher"),
    ("jokers", "Joker", "#8a4fd8", "verdeckt bis zur Zündung"),
    ("clubs", "Club", "#222222", "Neonschild"),
]

# E-07: Clubs zum Start, aus ihnen wählt das Austeilen.
START_CLUBS = ["club.techno_bunker", "club.senior_tea_dance", "club.space_lounge", "club.zoo_after_hours",
               "club.secret_cellar"]

# Geheimbund-Keller: Codewort und der Hinweis, der auf einer Rolle steckt.
CODEWOERTER = [
    ("Ananas", "Obst mit Krone"),
    ("Gummiente", "Schwimmt in jeder Badewanne"),
    ("Discokugel", "Dreht sich und glitzert"),
    ("Wackelpudding", "Zittert auf dem Teller"),
    ("Kronleuchter", "Hängt im Schloss von der Decke"),
]


def load(name: str) -> list[dict]:
    path = DATA / ("clubs/clubs.json" if name == "clubs" else f"decks/{name}.json")
    data = json.loads(path.read_text(encoding="utf-8"))
    return data.get("cards") or data.get("clubs") or []


def t(card: dict, field: str = "text") -> str:
    return (card.get(field) or {}).get(LANG, "")


# ---------- Druckfassung ----------

CSS = """
@page { size: A4; margin: 10mm; }
body { font-family: "Segoe UI", system-ui, sans-serif; margin: 0; }
.seite { display: grid; grid-template-columns: repeat(3, 63mm); grid-auto-rows: 88mm; gap: 3mm;
         justify-content: center; page-break-after: always; break-after: page; padding-top: 4mm; }
.karte { border: 0.4mm dashed #999; border-radius: 3mm; overflow: hidden; display: flex; flex-direction: column; }
.kopf { color: #fff; font-size: 9pt; font-weight: 700; padding: 2mm 3mm; display: flex; justify-content: space-between; }
.kopf small { font-weight: 400; opacity: .85; }
.name { font-size: 12pt; font-weight: 700; padding: 3mm 3mm 0; }
.text { font-size: 13pt; padding: 3mm; flex: 1; line-height: 1.25; }
.cues { font-size: 9pt; padding: 0 3mm 2mm; margin: 0; }
.cues li { margin-bottom: 1mm; }
.fuss { font-size: 6.5pt; color: #888; padding: 1.5mm 3mm; border-top: 0.3mm solid #eee; }
@media screen { body { background: #eee; } .seite { background: #fff; width: 210mm; margin: 0 auto 8mm; padding-bottom: 6mm; } }
"""


def karte_html(card: dict, label: str, farbe: str, sicht: str) -> str:
    e = html.escape
    teile = [f'<div class="karte"><div class="kopf" style="background:{farbe}">{e(label)}<small>{e(sicht)}</small></div>']
    titel = t(card, "title") or t(card, "name")
    if titel:
        teile.append(f'<div class="name">{e(titel)}</div>')
    if "ban" in card:
        teile.append(f'<div class="text"><b>Bann:</b> {e(card["ban"]["text"][LANG])}<br><br>'
                     f'<b>Pflicht:</b> {e(card["duty"]["text"][LANG])}</div>')
    else:
        teile.append(f'<div class="text">{e(t(card) or t(card, "rule"))}</div>')
    cues = (card.get("emergency") or {}).get(LANG)
    if cues:
        teile.append('<ol class="cues">' + "".join(f"<li>{e(c)}</li>" for c in cues) + "</ol>")
    tags = " · ".join(card.get("tags") or [])
    teile.append(f'<div class="fuss">{e(card["id"])}{" · " + e(tags) if tags else ""}</div></div>')
    return "".join(teile)


def druckfassung() -> Path:
    seiten = []
    for name, label, farbe, sicht in DECKS:
        karten = [karte_html(c, label, farbe, sicht) for c in load(name)]
        for i in range(0, len(karten), 9):
            seiten.append(f'<div class="seite">{"".join(karten[i:i + 9])}</div>')
    doc = (f'<!DOCTYPE html><html lang="de"><head><meta charset="utf-8"><title>Kommst hier nicht rein · Papier-Test</title>'
           f"<style>{CSS}</style></head><body>{''.join(seiten)}</body></html>")
    OUT.mkdir(parents=True, exist_ok=True)
    ziel = OUT / "karten.html"
    ziel.write_text(doc, encoding="utf-8")
    return ziel


# ---------- Ausgeteilte Partie ----------

def akt(runde: int, runden: int) -> str:
    """Wie core/Match/NightPlan.ActOf (Runde ab 1)."""
    if runde == runden:
        return "Afterhour (04:00)"
    peak = (runden - 1) // 2
    return "Peak-Time (01:00)" if runde > runden - 1 - peak else "Warm-up (22:00)"


def plaedoyer(spieler: int) -> tuple[int, int]:
    """Wie core/Round/PleaTiming: Sekunden pro Gast und Zahl der Eingelassenen."""
    if spieler <= 4:
        return 60, 1
    return (45, 2) if spieler <= 6 else (35, 2)


def erlaubt(order: dict, club: dict) -> bool:
    return not set(order.get("tags") or []) & set(club.get("excludes_order_tags") or [])


def auftrag(order: dict) -> str:
    return f"Bann: {order['ban']['text'][LANG]} Pflicht: {order['duty']['text'][LANG]}"


def partie(spieler: int, seed: int, namen: list[str] | None) -> Path:
    rng = random.Random(seed)
    namen = namen or [f"Spieler {i + 1}" for i in range(spieler)]
    rollen, ausreden, ziele = load("roles"), load("excuses"), load("secret_goals")
    auftraege, joker_deck = load("bouncer_orders"), load("jokers")
    clubs = [c for c in load("clubs") if c["id"] in START_CLUBS]
    runden = min(spieler, 5) if spieler >= 6 else spieler
    sek, rein = plaedoyer(spieler)
    tuer = rng.sample(namen, spieler)[:runden]
    club_folge = rng.sample(clubs, len(clubs))

    z = [f"# Partie für {spieler} Spieler (Seed {seed})", "",
         f"{runden} Runden{' („Kurze Nacht“, E-01)' if runden < spieler else ''}. Plädoyer {sek} s pro Gast, "
         f"der Türsteher lässt {rein} {'Gast' if rein == 1 else 'Gäste'} rein. Ablauf und Punkte: docs/cards/PAPIERTEST.md.",
         "", "## Vor der Partie: Joker (jeder einmal pro Partie, verdeckt)", ""]
    stapel: list[dict] = []
    for n in namen:  # ganzes Joker-&-Chaos-Deck, erst nach einmal Durchziehen doppelt (Konzept 4)
        if not stapel:
            stapel = rng.sample(joker_deck, len(joker_deck))
        j = stapel.pop()
        z.append(f"- **{n}:** {t(j, 'title')}. {t(j)}")

    for r in range(1, runden + 1):
        club = club_folge[(r - 1) % len(club_folge)]
        a = akt(r, runden)
        tw = tuer[r - 1]
        gaeste = [n for n in namen if n != tw]
        rng.shuffle(gaeste)
        moeglich = [o for o in auftraege if erlaubt(o, club)]
        order = rng.choice(moeglich)
        tipps = [order] + rng.sample([o for o in moeglich if o is not order], 2)
        rng.shuffle(tipps)
        pool = rollen
        if club["id"] == "club.zoo_after_hours":
            tiere = [c for c in rollen if "animal" in (c.get("tags") or [])]
            pool = tiere if len(tiere) >= len(gaeste) else rollen
        r_rollen = rng.sample(pool, len(gaeste))
        r_ausreden = rng.sample(ausreden, 2 * len(gaeste))
        r_ziele = rng.sample(ziele, len(gaeste))
        code = rng.choice(CODEWOERTER) if club["id"] == "club.secret_cellar" else None
        code_gast = rng.randrange(len(gaeste)) if code else -1

        z += ["", f"## Runde {r} · {a} · Club: {t(club, 'name')}", "",
              f"Neonschild: {t(club, 'rule')}", "",
              f"Reihenfolge in der Schlange: {', '.join(gaeste)}", "",
              f"**An {tw} (Türsteher), geheim:** {auftrag(order)}"]
        if code:
            z.append(f"  Codewort für den Geheimbund-Keller: **{code[0]}**")
        if a.startswith("Peak"):
            z.append("  Peak-Time: Megafon (du darfst jederzeit dazwischenrufen), Punkte doppelt (E-03, Testregel).")
        z.append("")
        for i, g in enumerate(gaeste):
            e1, e2 = r_ausreden[2 * i], r_ausreden[2 * i + 1]
            zeile = (f"- **An {g}:** Rolle (offen): {t(r_rollen[i])}. Wähle eine Ausrede: "
                     f"A) {t(e1)} [{' / '.join(e1['emergency'][LANG])}] oder B) {t(e2)} [{' / '.join(e2['emergency'][LANG])}]. "
                     f"Geheimziel (nur du): {t(r_ziele[i])}")
            if i == code_gast:
                zeile += f" Hinweis aufs Codewort: „{code[1]}“."
            if a.startswith("Afterhour"):
                c = rng.choice(joker_deck)
                zeile += f" Chaos-Karte für diese Runde: {t(c, 'title')}. {t(c)}"
            z.append(zeile)
        z += ["", "Auftrag raten (abgewiesene Gäste wählen eins davon):", ""]
        for k, o in enumerate(tipps, 1):
            z.append(f"{k}. {auftrag(o)}")
        richtig = tipps.index(order) + 1
        z += ["", f"<details><summary>Lösung</summary>Nummer {richtig}</details>"]

    OUT.mkdir(parents=True, exist_ok=True)
    ziel = OUT / f"partie-{spieler}-{seed}.md"
    ziel.write_text("\n".join(z) + "\n", encoding="utf-8")
    return ziel


def main() -> None:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--spieler", type=int, help="Partie für 3–8 Spieler austeilen")
    ap.add_argument("--seed", type=int, default=1)
    ap.add_argument("--namen", help="Kommagetrennte Spielernamen, Anzahl = --spieler")
    args = ap.parse_args()
    print(f">> {druckfassung().relative_to(ROOT)}")
    if args.spieler:
        if not 3 <= args.spieler <= 8:
            ap.error("--spieler muss zwischen 3 und 8 liegen")
        namen = [n.strip() for n in args.namen.split(",")] if args.namen else None
        if namen and len(namen) != args.spieler:
            ap.error("--namen braucht genau so viele Namen wie --spieler")
        print(f">> {partie(args.spieler, args.seed, namen).relative_to(ROOT)}")


if __name__ == "__main__":
    main()
