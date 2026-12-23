#!/usr/bin/env python3
"""Papierspiel: alle Karten, Spielmaterial, Bögen und Regelheft zum Ausdrucken und Spielen am Tisch.

  python3 tools/papierspiel.py                   # alle Karten nach build/papierspiel/
  python3 tools/papierspiel.py --umfang start    # kleiner Satz zum Reinschnuppern
  python3 tools/papierspiel.py --beschnitt       # zusätzlich eine Karte pro Seite mit 3 mm Beschnitt (Druckerei)
  python3 tools/papierspiel.py --pdf             # zusätzlich PDFs (braucht Node und Playwright)

Karten im Pokerformat 63 × 88 mm, 3 × 3 pro A4-Seite, Schnittkanten ohne Lücke. Die Karten kommen aus
game/data/decks/ und game/data/clubs/, die Spielregel aus docs/cards/PAPIERSPIEL.md (Teil bis
<!-- ende-regelheft -->). Begründung der Kartengröße und Abweichungen vom Steam-Spiel stehen dort auch.
"""
from __future__ import annotations

import argparse
import html
import json
import random
import re
import shutil
import subprocess
from dataclasses import dataclass, field
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
DATA = ROOT / "game" / "data"
REGELN = ROOT / "docs" / "cards" / "PAPIERSPIEL.md"
OUT = ROOT / "build" / "papierspiel"
LANG = "de"

KARTE_B, KARTE_H = 63, 88          # mm, Pokerformat
SPALTEN, ZEILEN = 3, 3             # pro A4-Seite
PRO_SEITE = SPALTEN * ZEILEN
BESCHNITT = 3                      # mm, nur für --beschnitt

# Stapel: Datei, Name auf der Karte, Farbe, Sichtbarkeit
STAPEL = {
    "roles": ("Rolle", "#d93a73", "offen"),
    "animal_roles": ("Rolle · Tier", "#d93a73", "offen"),
    "excuses": ("Ausrede", "#e8912a", "offen"),
    "secret_goals": ("Geheimziel", "#2f9a63", "nur für dich"),
    "bouncer_orders": ("Auftrag", "#2f66c9", "nur Türsteher"),
    "jokers": ("Joker", "#7d45cf", "verdeckt bis zum Zünden"),
    "clubs": ("Club", "#1d1d24", "offen in der Mitte"),
    "material": ("Spielmaterial", "#6b6f7a", ""),
}

# E-07: Clubs zum Start.
START_CLUBS = ["club.techno_bunker", "club.senior_tea_dance", "club.space_lounge", "club.zoo_after_hours",
               "club.secret_cellar"]

# Kurzname der Merkmale unten auf der Rollenkarte (tags.json → role_tags).
MERKMALE = {
    "animal": "Tier", "hat": "Hut", "glasses": "Brille", "mask": "Maske", "uniform": "Uniform",
    "supernatural": "Übernatürlich", "senior": "Senior", "fancy": "Schick", "sporty": "Sportlich",
    "royal": "Adel", "food": "Essen",
}
# Zeichen auf Aufträgen, die ein Club ausschließt (tags.json → order_tags).
ZEICHEN = {
    "address_du": "Duzen", "address_sie": "Siezen", "bouncer_talks": "Türsteher redet",
    "bans_animals": "Tierverbot", "long_words": "Lange Wörter", "bans_english": "Englisch-Verbot",
    "needs_humans": "Nicht im Zoo",
}

# Umfang „start“: so viele Karten je Stapel (ganze Seiten). Tierrollen sind ein eigener Stapel (Zoo).
START_UMFANG = {"roles": 45, "animal_roles": 18, "excuses": 72, "secret_goals": 36, "bouncer_orders": 18}
# Jedes Merkmal, das ein Start-Auftrag prüft, kommt in den Start-Rollen mindestens so oft vor.
START_MERKMAL_MIN = 4

# Texte, die am Tisch anders lauten als im Steam-Spiel (Mikro, Rollenkarte im Spiel usw.).
PAPIER_TEXTE = {
    "goal.yawn": "Gähn einmal laut mitten in deinem Plädoyer.",
    "goal.stare": "Hör mitten im Satz auf und starr ins Leere, bis jemand nachfragt.",
    "club.secret_cellar": "Ein Gast hat das Codewort auf einer Codewort-Karte. Wer es sagt, ist drin.",
}


@dataclass
class Karte:
    stapel: str
    titel: str = ""
    text: str = ""
    zeilen: list[str] = field(default_factory=list)      # Notfall-Stichworte o. Ä.
    abschnitte: list[tuple[str, str, str]] = field(default_factory=list)  # (Überschrift, Text, prüft)
    marken: list[str] = field(default_factory=list)      # Merkmale bzw. Zeichen unten
    hinweis: str = ""                                     # kleiner Text über dem Fuß
    fuss: str = ""                                        # Kartennummer, verrät nichts vom Inhalt
    id: str = ""                                          # ID aus den Daten (wird nicht gedruckt)
    leer: bool = False                                    # Blanko-Karte zum Selbstbeschriften
    klasse: str = ""                                      # zusätzliche CSS-Klasse


def load(name: str) -> list[dict]:
    path = DATA / ("clubs/clubs.json" if name == "clubs" else f"decks/{name}.json")
    data = json.loads(path.read_text(encoding="utf-8"))
    return data.get("cards") or data.get("clubs") or []


def t(card: dict, feld: str = "text") -> str:
    if feld in ("text", "rule") and card.get("id") in PAPIER_TEXTE:
        return PAPIER_TEXTE[card["id"]]
    return (card.get(feld) or {}).get(LANG, "")


def nummer(stapel: str, c: dict) -> str:
    """Nummer im Fuß statt der ID: IDs wie „role.napoleon“ verraten, was gemeint ist (externe Prüfung)."""
    datei = "roles" if stapel == "animal_roles" else stapel
    ids = [x["id"] for x in load(datei)]
    return f"{STAPEL[datei][0]} {ids.index(c['id']) + 1}"


def ist_tier(c: dict) -> bool:
    return "animal" in (c.get("tags") or [])


# ---------- Karten aus den Daten ----------

def rolle(c: dict) -> Karte:
    stapel = "animal_roles" if ist_tier(c) else "roles"
    marken = [MERKMALE.get(x, x) for x in c.get("tags") or []] or ["kein Merkmal"]
    return Karte(stapel, titel=t(c), marken=marken, fuss=nummer(stapel, c), id=c["id"])


def ausrede(c: dict) -> Karte:
    return Karte("excuses", text=t(c), zeilen=(c.get("emergency") or {}).get(LANG, []), fuss=nummer("excuses", c), id=c["id"])


def geheimziel(c: dict) -> Karte:
    return Karte("secret_goals", text=t(c), fuss=nummer("secret_goals", c), id=c["id"])


def pruefung(regel: dict) -> str:
    if regel.get("check") == "tag":
        return f"prüft: Rollenkarte ({MERKMALE.get(regel.get('tag'), regel.get('tag'))})"
    return "prüft: die Gruppe"


def auftrag(c: dict) -> Karte:
    return Karte("bouncer_orders",
                 abschnitte=[("Bann", t(c["ban"]), pruefung(c["ban"])), ("Pflicht", t(c["duty"]), pruefung(c["duty"]))],
                 marken=[ZEICHEN.get(x, x) for x in c.get("tags") or []], fuss=nummer("bouncer_orders", c), id=c["id"])


def joker(c: dict) -> Karte:
    return Karte("jokers", titel=t(c, "title"), text=t(c),
                 hinweis="Einmal pro Partie. In der Afterhour auch als Chaos-Karte.", fuss=nummer("jokers", c), id=c["id"])


def club(c: dict) -> Karte:
    aus = [ZEICHEN.get(x, x) for x in c.get("excludes_order_tags") or []]
    hinweis = []
    if aus:
        hinweis.append("Neuer Auftrag bei: " + ", ".join(aus))
    if c["id"] == "club.zoo_after_hours":
        hinweis.append("Gäste ziehen vom Tierstapel.")
    if c.get("codewords"):
        hinweis.append("Mit Codewort-Karten spielen. Der Türsteher sagt erst beim Urteil, ob das Wort fiel.")
    return Karte("clubs", titel=t(c, "name"), text=t(c, "rule"), hinweis=" ".join(hinweis),
                 marken=["Start-Club"] if c["id"] in START_CLUBS else ["Erweiterung"], fuss=nummer("clubs", c), id=c["id"])


# ---------- Spielmaterial (nur Papierfassung) ----------

def material() -> list[Karte]:
    m = "material"
    karten = [
        Karte(m, titel="Türsteher", text="Du stehst heute an der Tür. Zieh einen Auftrag und lass niemanden "
              "merken, was draufsteht.", hinweis="Wandert nach jeder Runde nach links."),
        Karte(m, titel="Peak-Time · 01:00", text="Alle Punkte dieser Runde zählen doppelt, auch die des Türstehers.",
              hinweis="Wer mag, rollt dem Türsteher eine Zeitung zum Megafon. Das hat keine Regelwirkung."),
        Karte(m, titel="Afterhour · 04:00", text="Letzte Runde. Jeder Gast zieht zusätzlich eine Chaos-Karte vom "
              "Joker-Stapel. Sie gilt nur in dieser Runde."),
        Karte(m, titel="Praktikant", text="Du wurdest gefeuert. Leg diese Karte in der nächsten Runde gut sichtbar "
              "vor dich.", hinweis="Nur zur Schau, ohne Regelwirkung: Alle sehen, wer zuletzt rausgeflogen ist."),
    ]
    for code in next((c.get("codewords") for c in load("clubs") if c.get("codewords")), []) or []:
        karten.append(Karte(m, titel="Codewort · geheim", text=f"„{code[LANG]}“", klasse="codewort",
                            hinweis="Zeig die Karte niemandem. Sag das Wort in deinem Plädoyer, dann bist du drin. "
                            "Der Türsteher kennt es und verrät erst beim Urteil, ob es fiel."))
    for _ in range(7):
        karten.append(Karte(m, titel="Kein Codewort · geheim", text="Du hast keins. Hör gut zu: Wer das Codewort in "
                            "seinem Plädoyer sagt, ist drin, egal von wem er es hat. Ob es fiel, zeigt das Urteil."))
    for _ in range(8):
        karten.append(Karte(m, titel="Beschwerde", text="Einmal pro Partie. Stimmst du bei einer "
                            "Beschwerde mit Ja, gibst du diese Karte ab, auch wenn sie scheitert."))
    for _ in range(2):
        karten.append(Karte(m, titel="Ablauf einer Runde", zeilen=ABLAUF))
        karten.append(Karte(m, titel="Punkte", zeilen=PUNKTE))
    return karten


# Spielhilfe: steht auf den Karten und auf jedem Spielerblatt.
ABLAUF = ["1. Club aufdecken (nicht in Runde 1), Karten ziehen", "2. Schlange ab links vom Türsteher",
          "3. Plädoyers, dabei Kommt-rein-Tipps notieren", "4. Urteil: bis zu 1 Gast (3 bis 4), sonst 2; Bann geht vor",
          "5. Türsteher notiert seine Nummer, Gäste raten, Auftrag prüfen, Beschwerde, Tipps, Geheimziele, "
          "Liebling, Punkte"]
PUNKTE = ["Rein +3 · Geheimziel +2", "Auftrag erraten +1 · Tipp +1 je Treffer", "Publikumsliebling +1",
          "Türsteher hält Auftrag +2, höchstens die Hälfte errät ihn +1", "Bestechung +1 · Gefeuert 0",
          "Clubregel gebrochen −1 (Mehrheit) · Peak-Time: alles doppelt"]


# ---------- Auswahl ----------

def stapel_karten(umfang: str, seed: int) -> dict[str, list[Karte]]:
    rng = random.Random(seed)
    rollen, ausreden, ziele, auftraege = load("roles"), load("excuses"), load("secret_goals"), load("bouncer_orders")
    if umfang == "start":
        auftraege = start_auftraege(auftraege, rng)
        rollen = start_rollen(rollen, auftraege, rng)
        ausreden = rng.sample(ausreden, START_UMFANG["excuses"])
        ziele = rng.sample(ziele, START_UMFANG["secret_goals"])
        reihenfolge = {c["id"]: i for i, c in enumerate(load("roles") + load("excuses") + load("secret_goals")
                                                        + load("bouncer_orders"))}
        rollen, ausreden, ziele, auftraege = (sorted(x, key=lambda c: reihenfolge[c["id"]])
                                              for x in (rollen, ausreden, ziele, auftraege))
    return {
        "roles": [rolle(c) for c in rollen if not ist_tier(c)],
        "animal_roles": [rolle(c) for c in rollen if ist_tier(c)],
        "excuses": [ausrede(c) for c in ausreden],
        "secret_goals": [geheimziel(c) for c in ziele],
        "bouncer_orders": [auftrag(c) for c in auftraege],
        "jokers": [joker(c) for c in load("jokers")],
        "clubs": [club(c) for c in load("clubs")],
        "material": material(),
    }


def start_auftraege(auftraege: list[dict], rng: random.Random) -> list[dict]:
    """Zufällige Aufträge, aber jeder Start-Club behält mindestens sechs passende (eigener + zwei zum Raten, Reserve)."""
    clubs = [c for c in load("clubs") if c["id"] in START_CLUBS]
    for _ in range(200):
        wahl = rng.sample(auftraege, START_UMFANG["bouncer_orders"])
        if all(sum(1 for o in wahl if not set(o.get("tags") or []) & set(c.get("excludes_order_tags") or [])) >= 6
               for c in clubs):
            return wahl
    raise SystemExit("Keine passende Auswahl an Aufträgen gefunden.")


def gepruefte_merkmale(auftraege: list[dict]) -> set[str]:
    """Merkmale, die Bann oder Pflicht dieser Aufträge über die Rollenkarte prüfen."""
    return {r["tag"] for o in auftraege for r in (o["ban"], o["duty"]) if r.get("check") == "tag" and r.get("tag")}


def start_rollen(rollen: list[dict], auftraege: list[dict], rng: random.Random) -> list[dict]:
    """Start-Rollen: ein voller Tierstapel und Menschen-Rollen, in denen jedes geprüfte Merkmal oft genug vorkommt.
    Sonst liegt etwa „Bann: essbar“ im Satz, aber keine einzige Essen-Rolle (externe Prüfung 11.12.2026)."""
    tiere = rng.sample([c for c in rollen if ist_tier(c)], START_UMFANG["animal_roles"])
    menschen = [c for c in rollen if not ist_tier(c)]
    rng.shuffle(menschen)
    wahl: list[dict] = []
    for tag in sorted(gepruefte_merkmale(auftraege) - {"animal"}):
        schon = sum(1 for c in wahl if tag in (c.get("tags") or []))
        for c in [c for c in menschen if tag in (c.get("tags") or []) and c not in wahl][:max(0, START_MERKMAL_MIN - schon)]:
            wahl.append(c)
    wahl += [c for c in menschen if c not in wahl][:START_UMFANG["roles"] - len(wahl)]
    return tiere + wahl[:START_UMFANG["roles"]]


def seiten_fuellen(karten: list[Karte], stapel: str) -> list[Karte]:
    """Füllt die letzte Seite mit Blanko-Karten desselben Stapels (für eigene Ideen)."""
    rest = (-len(karten)) % PRO_SEITE
    return karten + [Karte(stapel, leer=True) for _ in range(rest)]


# ---------- HTML ----------

CSS = """
@page { size: A4; margin: 0; }
* { box-sizing: border-box; }
html, body { margin: 0; padding: 0; }
body { font-family: "Inter", "Segoe UI", "Helvetica Neue", Arial, sans-serif; color: #1b1b22;
       -webkit-print-color-adjust: exact; print-color-adjust: exact; }
.seite { width: 210mm; height: 297mm; position: relative; page-break-after: always; break-after: page; overflow: hidden; }
.raster { position: absolute; left: 10.5mm; top: 16.5mm; width: 189mm; height: 264mm; display: grid;
          grid-template-columns: repeat(3, 63mm); grid-template-rows: repeat(3, 88mm); }
.schnitt { position: absolute; background: #777; }
.seitenfuss { position: absolute; left: 10.5mm; right: 10.5mm; bottom: 6mm; font-size: 7pt; color: #888;
              display: flex; justify-content: space-between; }
.karte { width: 63mm; height: 88mm; border: 0.15mm solid #c8c8c8; display: flex; flex-direction: column;
         overflow: hidden; background: #fff; position: relative; }
.kopf { color: #fff; font-size: 8pt; font-weight: 700; letter-spacing: .04em; text-transform: uppercase;
        padding: 2.2mm 3.5mm 2mm; display: flex; justify-content: space-between; align-items: baseline; }
.kopf small { font-weight: 500; text-transform: none; letter-spacing: 0; opacity: .9; font-size: 7pt; }
.inhalt { flex: 1; padding: 3.5mm; display: flex; flex-direction: column; gap: 2mm; }
.titel { font-size: 13pt; font-weight: 800; line-height: 1.15; }
.roles .inhalt { justify-content: center; text-align: center; }
.roles .titel { font-size: 15pt; }
.text { font-size: 11pt; line-height: 1.28; }
.excuses .text { font-size: 12pt; font-weight: 700; }
.secret_goals .inhalt { justify-content: center; }
.secret_goals .text { font-size: 13pt; font-weight: 600; text-align: center; }
.karte.clubs { background: #26222e; }
.clubs .inhalt { justify-content: center; text-align: center; color: #fff; }
.clubs .marke { color: #ff5fa2; }
.clubs .fuss { color: #77778a; }
.clubs .titel { font-size: 16pt; color: #ff5fa2; }
.clubs .text { font-size: 12pt; }
.clubs .hinweis { color: #cfcfe0; }
.zeilen { margin: auto 0 0; padding: 0; list-style: none; font-size: 8.6pt; line-height: 1.25; }
.zeilen li { padding: 1.2mm 0; border-top: 0.15mm solid #e6e6e6; }
.excuses .zeilen li::before { content: counter(z) ". "; counter-increment: z; font-weight: 700; color: #e8912a; }
.excuses .zeilen { counter-reset: z; }
.abschnitt { font-size: 10.6pt; line-height: 1.25; }
.abschnitt b { display: block; font-size: 8pt; text-transform: uppercase; letter-spacing: .05em; color: #2f66c9; }
.abschnitt i { display: block; font-size: 7pt; color: #777; font-style: normal; margin-top: .6mm; }
.marken { display: flex; flex-wrap: wrap; gap: 1mm; justify-content: center; padding: 0 3mm 1.5mm; }
.marke { font-size: 6.8pt; font-weight: 700; border: 0.25mm solid currentColor; border-radius: 1.2mm;
         padding: .2mm 1.4mm; color: #555; }
.roles .marke, .animal_roles .marke { color: #d93a73; font-size: 9pt; padding: .4mm 2mm; }
.roles .inhalt, .animal_roles .inhalt { justify-content: center; text-align: center; }
.roles .titel, .animal_roles .titel { font-size: 15pt; }
.marken.oben { transform: rotate(180deg); padding-top: 1.5mm; }
.bouncer_orders .marke { color: #2f66c9; }
.hinweis { font-size: 7.4pt; color: #666; line-height: 1.25; }
.fuss { font-size: 5.6pt; color: #9a9a9a; padding: 1mm 3.5mm 1.4mm; }
.material .text { font-size: 11.5pt; }
.codewort .inhalt { justify-content: center; text-align: center; }
.codewort .text { font-size: 19pt; font-weight: 800; }
.material .zeilen { margin: 0; font-size: 8.4pt; }
.leer .inhalt { justify-content: flex-end; gap: 0; }
.leer .linie { border-bottom: 0.2mm solid #d0d0d0; height: 8mm; }
.leer .hinweis { margin-top: 2mm; }
/* Rückseiten */
.ruecken { width: 63mm; height: 88mm; padding: 2.5mm; background: #fff; }
.ruecken .flaeche { width: 100%; height: 100%; border-radius: 2.5mm; border: 1.6mm solid; background: #fff;
                    display: flex; flex-direction: column; align-items: center; justify-content: center;
                    text-align: center; gap: 3mm; }
.ruecken .spiel { font-size: 8pt; letter-spacing: .25em; text-transform: uppercase; color: #555; }
.ruecken .art { font-size: 17pt; font-weight: 800; }
.ruecken .tuer { width: 16mm; height: 22mm; border: 0.7mm solid currentColor; border-radius: 8mm 8mm 0 0; }
/* Beschnitt: eine Karte pro Seite */
.beschnitt-seite { width: 69mm; height: 94mm; page-break-after: always; break-after: page; overflow: hidden; }
.beschnitt-seite .karte { width: 69mm; height: 94mm; border: 0; padding: 3mm; }
.beschnitt-seite .kopf { margin: -3mm -3mm 0; padding-top: 5.2mm; padding-left: 6.5mm; padding-right: 6.5mm; }
@media screen { body { background: #ddd; } .seite, .beschnitt-seite { background: #fff; margin: 0 auto 8mm; box-shadow: 0 1mm 4mm #0003; } }
"""


def karte_html(k: Karte) -> str:
    e = html.escape
    name, farbe, sicht = STAPEL[k.stapel]
    teile = [f'<div class="karte {k.stapel} {k.klasse}{" leer" if k.leer else ""}">',
             f'<div class="kopf" style="background:{farbe}"><span>{e(name)}</span><small>{e(sicht)}</small></div>',
             '<div class="inhalt">']
    if k.leer:
        teile.append('<div class="linie"></div>' * 5 + '<div class="hinweis">Deine Idee. Schreib sie auf und gib sie '
                     'nach dem Spiel weiter.</div>')
    else:
        if k.titel:
            teile.append(f'<div class="titel">{e(k.titel)}</div>')
        if k.text:
            teile.append(f'<div class="text">{e(k.text)}</div>')
        for kopf, text, prueft in k.abschnitte:
            teile.append(f'<div class="abschnitt"><b>{e(kopf)}</b>{e(text)}<i>{e(prueft)}</i></div>')
        if k.hinweis:
            teile.append(f'<div class="hinweis">{e(k.hinweis)}</div>')
        if k.zeilen:
            teile.append('<ul class="zeilen">' + "".join(f"<li>{e(z)}</li>" for z in k.zeilen) + "</ul>")
    teile.append("</div>")
    if k.marken:
        marken = "".join(f'<span class="marke">{e(m)}</span>' for m in k.marken)
        if k.stapel in ("roles", "animal_roles"):
            # Kopfüber oben, damit der Türsteher gegenüber die Merkmale lesen kann.
            teile.insert(2, f'<div class="marken oben">{marken}</div>')
        teile.append(f'<div class="marken">{marken}</div>')
    teile.append(f'<div class="fuss">{e(k.fuss)}</div></div>')
    return "".join(teile)


def ruecken_html(stapel: str | None) -> str:
    if stapel is None:
        return '<div class="ruecken"></div>'
    name, farbe, _ = STAPEL[stapel]
    # Tintensparend: farbiger Rahmen und Schrift statt vollflächiger Farbe (externe Prüfung 11.12.2026).
    return (f'<div class="ruecken"><div class="flaeche" style="border-color:{farbe};color:{farbe}"><div class="spiel">Kommst hier '
            f'nicht rein</div><div class="tuer"></div><div class="art">{html.escape(name)}</div></div></div>')


def schnittmarken() -> str:
    """Kurze Linien im Rand an jeder Schnittkante (5 mm lang, 1 mm Abstand zum Raster)."""
    links, oben, b, h = 10.5, 16.5, SPALTEN * KARTE_B, ZEILEN * KARTE_H
    teile = []
    for i in range(SPALTEN + 1):
        x = links + i * KARTE_B
        for y in (oben - 6, oben + h + 1):
            teile.append(f'<div class="schnitt" style="left:{x - 0.1:.2f}mm;top:{y}mm;width:0.2mm;height:5mm"></div>')
    for j in range(ZEILEN + 1):
        y = oben + j * KARTE_H
        for x in (links - 6, links + b + 1):
            teile.append(f'<div class="schnitt" style="left:{x}mm;top:{y - 0.1:.2f}mm;width:5mm;height:0.2mm"></div>')
    return "".join(teile)


def seite(inhalt: list[str], fuss_links: str, fuss_rechts: str) -> str:
    return (f'<div class="seite">{schnittmarken()}<div class="raster">{"".join(inhalt)}</div>'
            f'<div class="seitenfuss"><span>{html.escape(fuss_links)}</span><span>{html.escape(fuss_rechts)}</span></div></div>')


def dokument(titel: str, body: str, css: str = CSS) -> str:
    return (f'<!DOCTYPE html><html lang="de"><head><meta charset="utf-8"><title>{html.escape(titel)}</title>'
            f"<style>{css}</style></head><body>{body}</body></html>")


def seitenplan(stapel: dict[str, list[Karte]]) -> list[tuple[str, list[Karte]]]:
    """Seiten in Druckreihenfolge; jede Seite hat nur Karten eines Stapels, damit die Rückseiten passen."""
    plan = []
    for name, karten in stapel.items():
        voll = seiten_fuellen(karten, name)
        for i in range(0, len(voll), PRO_SEITE):
            plan.append((name, voll[i:i + PRO_SEITE]))
    return plan


def gespiegelt(i: int) -> int:
    """Platz auf der Rückseite beim Wenden über die lange Kante: Spalten tauschen."""
    zeile, spalte = divmod(i, SPALTEN)
    return zeile * SPALTEN + (SPALTEN - 1 - spalte)


def karten_dokumente(plan: list[tuple[str, list[Karte]]], umfang: str) -> tuple[str, str, str]:
    """Vorderseiten, Rückseiten und beides abwechselnd (für beidseitigen Druck über die lange Kante)."""
    vorn, hinten = [], []
    gesamt = len(plan)
    for nr, (name, karten) in enumerate(plan, 1):
        label = f"Kommst hier nicht rein · {STAPEL[name][0]} · Umfang {umfang}"
        vorn.append(seite([karte_html(k) for k in karten], label, f"Seite {nr} von {gesamt} · Vorderseiten"))
        plaetze = [ruecken_html(None)] * PRO_SEITE
        for i in range(len(karten)):
            plaetze[gespiegelt(i)] = ruecken_html(name)
        hinten.append(seite(plaetze, label, f"Seite {nr} von {gesamt} · Rückseiten"))
    beidseitig = "".join(v + h for v, h in zip(vorn, hinten))
    return (dokument("Kommst hier nicht rein · Karten", "".join(vorn)),
            dokument("Kommst hier nicht rein · Rückseiten", "".join(hinten)),
            dokument("Kommst hier nicht rein · Karten beidseitig", beidseitig))


def beschnitt_dokument(plan: list[tuple[str, list[Karte]]]) -> str:
    seiten = [f'<div class="beschnitt-seite">{karte_html(k)}</div>' for _, karten in plan for k in karten if not k.leer]
    css = CSS.replace("@page { size: A4; margin: 0; }", f"@page {{ size: {KARTE_B + 2 * BESCHNITT}mm "
                      f"{KARTE_H + 2 * BESCHNITT}mm; margin: 0; }}")
    return dokument("Kommst hier nicht rein · Druckerei", "".join(seiten), css)


# ---------- Bögen ----------

BOGEN_CSS = """
.bogen { padding: 14mm 14mm 10mm; }
.bogen h1 { font-size: 16pt; margin: 0 0 1mm; }
.bogen p { font-size: 9pt; margin: 0 0 4mm; color: #444; }
.bogen table { border-collapse: collapse; width: 100%; table-layout: fixed; }
.bogen th, .bogen td { border: 0.3mm solid #444; font-size: 9pt; text-align: center; padding: 0; }
.bogen th { background: #eee; padding: 1.5mm 1mm; }
.punkte td { height: 17mm; }
.punkte .nr { width: 15mm; font-weight: 700; }
.punkte .aktkopf { width: 28mm; }
.punkte td.akt { font-size: 8pt; width: 26mm; text-align: left; padding-left: 2mm; color: #444; }
.halb { height: 148.5mm; border-bottom: 0.3mm dashed #999; padding: 9mm 12mm 6mm; }
.halb:last-child { border-bottom: 0; }
.halb h1 { font-size: 13pt; margin: 0 0 1mm; display: flex; justify-content: space-between; }
.halb h1 span { font-weight: 400; font-size: 10pt; }
.halb p { font-size: 8pt; margin: 0 0 2.5mm; color: #444; }
.wetten td { height: 9.5mm; }
.wetten .nr { width: 14mm; font-weight: 700; }
.wetten .tipp { width: 24mm; font-size: 8pt; color: #666; }
.wetten th { font-size: 8pt; }
.wetten td { height: 8.2mm; }
.wetten .abzug { width: 16mm; }
.hilfe { display: flex; gap: 4mm; margin-top: 2mm; font-size: 6.6pt; line-height: 1.3; color: #333; }
.hilfe div { flex: 1; }
"""


def akte(runden: int) -> list[str]:
    """Wie core/Match/NightPlan: letzte Runde Afterhour, davor ⌊(R−1)/2⌋ Runden Peak-Time."""
    peak = (runden - 1) // 2
    return ["Warm-up" if r < runden - 1 - peak else ("Afterhour" if r == runden - 1 else "Peak-Time ×2")
            for r in range(runden)]


def boegen_dokument() -> str:
    seiten = []
    zeilen = "".join(f'<tr><td class="nr">{r}</td><td class="akt"></td>' + "<td></td>" * 8 + "</tr>" for r in range(1, 9))
    plan = " · ".join(f"{n} Runden: " + ", ".join(akte(n)) for n in (3, 4, 5))
    seiten.append(
        '<div class="seite bogen punkte"><h1>Punkteblock</h1>'
        f"<p>Namen oben eintragen, pro Runde die Punkte. Akt in die zweite Spalte. {html.escape(plan)}. "
        "Ab 6 Personen Kurze Nacht mit 5 Runden, Volle Nacht siehe Regelheft. Peak-Time zählt doppelt.</p>"
        '<table><tr><th class="nr">Runde</th><th class="aktkopf">Akt</th>' + "<th></th>" * 8 + f"</tr>{zeilen}"
        '<tr><th colspan="2">Summe</th>' + "<td></td>" * 8 + "</tr></table></div>")
    # Spielerblatt (externe Prüfung 11.12.2026): Tipps mit Namen statt Platznummern (Plätze wandern beim
    # Vordrängeln), eine Spalte für Abzüge und die Spielhilfe auf jedem Blatt.
    reihe = "".join(f'<tr><td class="nr">{r}</td><td></td><td></td><td class="tipp">1 · 2 · 3</td><td></td><td></td></tr>'
                    for r in range(1, 9))
    hilfe = ('<div class="hilfe"><div><b>Ablauf</b>' + "".join(f"<br>{html.escape(z)}" for z in ABLAUF) + "</div>"
             '<div><b>Punkte</b>' + "".join(f"<br>{html.escape(z)}" for z in PUNKTE) + "</div></div>")
    blatt = ('<div class="halb bogen"><h1>Spielerblatt <span>Name: ______________________</span></h1>'
             "<p>Kommt-rein-Tipps: Während der Plädoyers schreibst du die Namen der Gäste auf, die du drin siehst, "
             "so viele, wie es Plätze gibt (1 oder 2). Ein Name steht, sobald dessen Plädoyer endet. Auftrag: Als "
             "Türsteher kreist du deine echte Nummer ein, bevor die anderen raten; als abgewiesener Gast deinen Tipp. "
             "Abzüge: Petz-Minuspunkte dieser Runde.</p>"
             '<table class="wetten"><tr><th class="nr">Runde</th><th>Tipp 1 (Name)</th><th>Tipp 2 (Name)</th>'
             '<th class="tipp">Auftrag</th><th class="abzug">Abzüge</th><th>Notiz</th>'
             f"</tr>{reihe}</table>{hilfe}</div>")
    for _ in range(4):
        seiten.append(f'<div class="seite">{blatt}{blatt}</div>')
    return dokument("Kommst hier nicht rein · Bögen", "".join(seiten), CSS + BOGEN_CSS)


# ---------- Regelheft ----------

REGEL_CSS = """
@page { size: A4; margin: 14mm 15mm; }
body { font-size: 9.6pt; line-height: 1.4; }
.regeln { column-count: 2; column-gap: 8mm; }
h1 { font-size: 20pt; margin: 0 0 3mm; column-span: all; }
h2 { font-size: 12.5pt; margin: 4mm 0 1.5mm; color: #d93a73; break-after: avoid; }
h3 { font-size: 10.5pt; margin: 3mm 0 1mm; break-after: avoid; }
p { margin: 0 0 2mm; }
ul, ol { margin: 0 0 2mm; padding-left: 5mm; }
li { margin-bottom: .8mm; }
table { border-collapse: collapse; width: 100%; margin: 1mm 0 2.5mm; font-size: 8.6pt; break-inside: avoid; }
th, td { border-bottom: 0.2mm solid #ccc; text-align: left; padding: .8mm 1mm; vertical-align: top; }
th { border-bottom: 0.4mm solid #888; }
code { font-size: 8.6pt; }
@media screen { body { max-width: 190mm; margin: 10mm auto; } }
"""


def inline(text: str) -> str:
    text = html.escape(text, quote=False)
    text = re.sub(r"\*\*(.+?)\*\*", r"<b>\1</b>", text)
    return re.sub(r"`(.+?)`", r"<code>\1</code>", text)


def markdown_html(md: str) -> str:
    """Genug Markdown für die Spielregel: Überschriften, Absätze, Listen (auch eingerückte Fortsetzungen), Tabellen."""
    aus: list[str] = []
    zeilen = md.splitlines()
    i = 0
    while i < len(zeilen):
        z = zeilen[i]
        if not z.strip():
            i += 1
            continue
        if m := re.match(r"(#{1,3}) (.*)", z):
            n = len(m.group(1))
            aus.append(f"<h{n}>{inline(m.group(2))}</h{n}>")
            i += 1
        elif z.startswith("|"):
            reihen = []
            while i < len(zeilen) and zeilen[i].startswith("|"):
                reihen.append([c.strip() for c in zeilen[i].strip().strip("|").split("|")])
                i += 1
            kopf, rumpf = reihen[0], [r for r in reihen[1:] if not all(set(c) <= set(":- ") for c in r)]
            aus.append("<table><tr>" + "".join(f"<th>{inline(c)}</th>" for c in kopf) + "</tr>"
                       + "".join("<tr>" + "".join(f"<td>{inline(c)}</td>" for c in r) + "</tr>" for r in rumpf)
                       + "</table>")
        elif re.match(r"(- |\d+\. )", z):
            tag = "ol" if z[0].isdigit() else "ul"
            punkte: list[str] = []
            while i < len(zeilen) and (re.match(r"(- |\d+\. )", zeilen[i]) or zeilen[i].startswith("  ")):
                if zeilen[i].startswith("  "):
                    punkte[-1] += " " + zeilen[i].strip()
                else:
                    punkte.append(re.sub(r"^(- |\d+\. )", "", zeilen[i]))
                i += 1
            aus.append(f"<{tag}>" + "".join(f"<li>{inline(p)}</li>" for p in punkte) + f"</{tag}>")
        else:
            absatz = []
            while i < len(zeilen) and zeilen[i].strip() and not re.match(r"(#|\||- |\d+\. )", zeilen[i]):
                absatz.append(zeilen[i].strip())
                i += 1
            aus.append(f"<p>{inline(' '.join(absatz))}</p>")
    return "".join(aus)


def regeln_dokument() -> str:
    md = REGELN.read_text(encoding="utf-8").split("<!-- ende-regelheft -->")[0]
    return (f'<!DOCTYPE html><html lang="de"><head><meta charset="utf-8"><title>Kommst hier nicht rein · Spielregel</title>'
            f'<style>{CSS.split("/* Rückseiten */")[0].replace("@page { size: A4; margin: 0; }", "")}{REGEL_CSS}'
            f'</style></head><body><div class="regeln">{markdown_html(md)}</div></body></html>')


# ---------- Ausgabe ----------

def pdf(dateien: list[Path]) -> None:
    node = shutil.which("node")
    if not node:
        print("!! Für --pdf fehlt Node. Die HTML-Dateien lassen sich im Browser als PDF drucken.")
        return
    skript = ("const {chromium}=require('playwright');(async()=>{const b=await chromium.launch();"
              "const p=await b.newPage();for(const f of process.argv.slice(1)){"
              "await p.goto('file://'+f,{waitUntil:'load'});"
              "await p.pdf({path:f.replace(/\\.html$/,'.pdf'),preferCSSPageSize:true,printBackground:true});}"
              "await b.close();})().catch(e=>{console.error(e.message);process.exit(1)});")
    ergebnis = subprocess.run([node, "-e", skript, *[str(d.resolve()) for d in dateien]], capture_output=True, text=True)
    if ergebnis.returncode:
        print("!! PDF ging nicht (Playwright für Node installiert?):", ergebnis.stderr.strip()[:300])
        return
    for d in dateien:
        print(f">> {d.with_suffix('.pdf').relative_to(ROOT)}")


def erzeugen(umfang: str = "komplett", seed: int = 1, beschnitt: bool = False, ziel: Path = OUT) -> list[Path]:
    ziel = ziel.resolve()
    stapel = stapel_karten(umfang, seed)
    plan = seitenplan(stapel)
    vorn, hinten, beidseitig = karten_dokumente(plan, umfang)
    ziel.mkdir(parents=True, exist_ok=True)
    dateien = {"karten.html": vorn, "rueckseiten.html": hinten, "karten-beidseitig.html": beidseitig,
               "boegen.html": boegen_dokument(),
               "regeln.html": regeln_dokument()}
    if beschnitt:
        dateien["karten-druckerei.html"] = beschnitt_dokument(plan)
    pfade = []
    for name, inhalt in dateien.items():
        pfad = ziel / name
        pfad.write_text(inhalt, encoding="utf-8")
        pfade.append(pfad)
    karten = sum(1 for _, s in plan for k in s if not k.leer)
    print(f">> {len(plan)} Kartenseiten, {karten} Karten, {len(plan) * PRO_SEITE - karten} Blanko-Karten")
    return pfade


def main() -> None:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--umfang", choices=["komplett", "start"], default="komplett")
    ap.add_argument("--seed", type=int, default=1, help="Auswahl beim Umfang „start“")
    ap.add_argument("--beschnitt", action="store_true", help="eine Karte pro Seite mit 3 mm Beschnitt (Druckerei)")
    ap.add_argument("--pdf", action="store_true", help="zusätzlich PDFs erzeugen (Node + Playwright)")
    ap.add_argument("--out", type=Path, default=OUT)
    args = ap.parse_args()
    pfade = erzeugen(args.umfang, args.seed, args.beschnitt, args.out)
    for p in pfade:
        print(f">> {p.relative_to(ROOT) if p.is_relative_to(ROOT) else p}")
    if args.pdf:
        pdf(pfade)


if __name__ == "__main__":
    main()
