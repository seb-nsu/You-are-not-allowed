#!/usr/bin/env python3
"""Papier-Test (Umsetzungsplan 0P.3): Karten zum Ausdrucken und ausgeteilte Partien für Discord.

  python3 tools/karten_druck.py                        # build/papiertest/karten.html (alle Karten, A4, 3×3)
  python3 tools/karten_druck.py --spieler 5 --seed 7   # zusätzlich build/papiertest/partie-5-7.md

Die Karten kommen aus game/data/decks/ und game/data/clubs/. Ausgeteilt wird nach Konzept 3 und 6.2:
Rundenzahl = Spieler (ab 6 Spielern „Kurze Nacht“ mit höchstens 5 Runden, E-01), Akte wie core/Match/NightPlan,
Club wechselt jede Runde (E-05), Auftrag = Bann + Pflicht ohne Ausschluss (wie core/Cards/Bouncer.Compatible).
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
    ("bouncer_rules", "Türsteher", "#2f6fd6", "nur Türsteher"),
    ("jokers", "Joker", "#8a4fd8", "verdeckt bis zur Zündung"),
    ("clubs", "Club", "#222222", "Neonschild"),
]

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
    return json.loads(path.read_text(encoding="utf-8"))["cards"]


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
    kind = card.get("kind")
    if kind:
        label = f"{label} · {'Bann' if kind == 'ban' else 'Pflicht'}"
    if card.get("chaos"):
        label = "Chaos"
    teile = [f'<div class="karte"><div class="kopf" style="background:{farbe}">{e(label)}<small>{e(sicht)}</small></div>']
    if t(card, "name"):
        teile.append(f'<div class="name">{e(t(card, "name"))}</div>')
    teile.append(f'<div class="text">{e(t(card))}</div>')
    cues = (card.get("cues") or {}).get(LANG)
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


def vertraeglich(ban: dict, must: dict, club: str) -> bool:
    ex_b, ex_m = set(ban.get("excludes") or []), set(must.get("excludes") or [])
    return must["id"] not in ex_b and ban["id"] not in ex_m and club not in ex_b and club not in ex_m


def partie(spieler: int, seed: int, namen: list[str] | None) -> Path:
    rng = random.Random(seed)
    namen = namen or [f"Spieler {i + 1}" for i in range(spieler)]
    rollen, ausreden, ziele = load("roles"), load("excuses"), load("secret_goals")
    regeln, joker_deck, clubs = load("bouncer_rules"), load("jokers"), load("clubs")
    chaos = [j for j in joker_deck if j.get("chaos")]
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
        z.append(f"- **{n}:** {t(j, 'name')}. {t(j)}")

    for r in range(1, runden + 1):
        club = club_folge[(r - 1) % len(club_folge)]
        a = akt(r, runden)
        tw = tuer[r - 1]
        gaeste = [n for n in namen if n != tw]
        rng.shuffle(gaeste)
        paare = [(b, m) for b in regeln if b["kind"] == "ban" for m in regeln
                 if m["kind"] == "must" and vertraeglich(b, m, club["id"])]
        ban, must = rng.choice(paare)
        andere = [p for p in paare if p != (ban, must)]
        koeder = rng.sample(andere, 2)
        tipps = [(ban, must)] + koeder
        rng.shuffle(tipps)
        pool = rollen
        if club["id"] == "club.zoo_after_hours":
            tiere = [c for c in rollen if "tier" in (c.get("tags") or [])]
            pool = tiere if len(tiere) >= len(gaeste) else rollen
        r_rollen = rng.sample(pool, len(gaeste))
        r_ausreden = rng.sample(ausreden, 2 * len(gaeste))
        r_ziele = rng.sample(ziele, len(gaeste))
        code = rng.choice(CODEWOERTER) if club["id"] == "club.secret_cellar" else None
        code_gast = rng.randrange(len(gaeste)) if code else -1

        z += ["", f"## Runde {r} · {a} · Club: {t(club, 'name')}", "",
              f"Neonschild: „{t(club)}“", "",
              f"Reihenfolge in der Schlange: {', '.join(gaeste)}", "",
              f"**An {tw} (Türsteher), geheim:** Bann: {t(ban)} Pflicht: {t(must)}"]
        if code:
            z.append(f"  Codewort für den Geheimbund-Keller: **{code[0]}**")
        if a.startswith("Peak"):
            z.append("  Peak-Time: Megafon (du darfst jederzeit dazwischenrufen), Punkte doppelt (E-03, Testregel).")
        z.append("")
        for i, g in enumerate(gaeste):
            e1, e2 = r_ausreden[2 * i], r_ausreden[2 * i + 1]
            zeile = (f"- **An {g}:** Rolle (offen): {t(r_rollen[i])}. Wähle eine Ausrede: "
                     f"A) {t(e1)} [{' / '.join(e1['cues'][LANG])}] oder B) {t(e2)} [{' / '.join(e2['cues'][LANG])}]. "
                     f"Geheimziel (nur du): {t(r_ziele[i])}")
            if i == code_gast:
                zeile += f" Hinweis aufs Codewort: „{code[1]}“."
            if a.startswith("Afterhour"):
                c = rng.choice(chaos)
                zeile += f" Chaos-Karte für diese Runde: {t(c, 'name')}. {t(c)}"
            z.append(zeile)
        z += ["", "Auftrag raten (abgewiesene Gäste wählen eins davon):", ""]
        for k, (b, m) in enumerate(tipps, 1):
            z.append(f"{k}. {t(b)} + {t(m)}")
        richtig = tipps.index((ban, must)) + 1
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
