"""Gestaltung des Papierspiels: Schriften, Symbole, Karten und Rückseiten als HTML/CSS.

Gleiche Linie wie die Oberfläche im Spiel (docs/ART-BIBLE.md, Abschnitt 10): Anton für Titel, Barlow für Text, eine Farbe
je Kartenart, Symbole aus game/assets/ui/icons/. Rollenporträts kommen aus build/portraits/ (tools/portraits.sh); fehlen
sie, zeigt die Karte groß das Symbol des ersten Merkmals. Schriftgrößen passt ein kleines Skript in der Seite an (`fit`).
"""
from __future__ import annotations

import base64
import html
import json
import math
import re
from functools import lru_cache
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
ASSETS = ROOT / "game" / "assets"
SYMBOLE = ASSETS / "ui" / "icons"
PORTRAETS = ROOT / "build" / "portraits"
SCHRIFTEN = {("Anton", 400): "Anton-Regular", ("Barlow", 500): "Barlow-Medium", ("Barlow", 700): "Barlow-Bold"}
NACHT = "#121118"
OHNE_MERKMAL = "kein Merkmal"

# Symbol im Kopf und auf der Rückseite je Stapel.
STAPEL_SYMBOL = {"roles": "kind_role", "animal_roles": "tag_animal", "excuses": "kind_excuse", "secret_goals": "kind_goal",
                 "bouncer_orders": "kind_order", "jokers": "kind_joker", "clubs": "kind_club", "material": "kind_material"}


def dunkel_auf(farbe: str) -> bool:
    """Dunkle Schrift auf hellen Farben, weiße auf dunklen (relative Leuchtdichte nach WCAG)."""
    kanal = [int(farbe[i:i + 2], 16) / 255 for i in (1, 3, 5)]
    r, g, b = [c / 12.92 if c <= 0.03928 else ((c + 0.055) / 1.055) ** 2.4 for c in kanal]
    return 0.2126 * r + 0.7152 * g + 0.0722 * b > 0.19


@lru_cache(maxsize=None)
def schriften_css() -> str:
    """Schriften direkt im CSS, damit die HTML-Dateien ohne Installation überall gleich aussehen."""
    return "".join(
        f'@font-face {{ font-family: "{name}"; font-weight: {dicke}; src: url(data:font/ttf;base64,'
        f'{base64.b64encode((ASSETS / "fonts" / f"{datei}.ttf").read_bytes()).decode()}); }}\n'
        for (name, dicke), datei in SCHRIFTEN.items())


def strahlen() -> str:
    """Strahlenkranz hinter Figuren und Symbolen, als ein Pfad."""
    n, teile = 14, []
    for i in range(n):
        a, b = (2 * math.pi * (i + d) / n for d in (0, 0.5))
        teile.append(f"M50 50L{50 + 80 * math.cos(a):.1f} {50 + 80 * math.sin(a):.1f}L{50 + 80 * math.cos(b):.1f} "
                     f"{50 + 80 * math.sin(b):.1f}Z")
    return "".join(teile)


@lru_cache(maxsize=None)
def vorrat() -> str:
    """Alle Symbole einmal pro Dokument; die Karten verweisen mit <use> darauf."""
    teile = [f'<symbol id="strahlen" viewBox="0 0 100 100" preserveAspectRatio="xMidYMid slice"><path fill="currentColor" '
             f'd="{strahlen()}"/></symbol>']
    for datei in sorted(SYMBOLE.glob("*.svg")):
        inhalt = re.sub(r"^.*?<svg[^>]*>|</svg>\s*$", "", datei.read_text(encoding="utf-8"), flags=re.S)
        teile.append(f'<symbol id="i-{datei.stem}" viewBox="0 0 64 64">{inhalt.replace("#fff", "currentColor")}</symbol>')
    return f'<svg width="0" height="0" style="position:absolute">{"".join(teile)}</svg>'


def symbol(name: str, klasse: str = "") -> str:
    return f'<svg class="ic {klasse}"><use href="#i-{name}"/></svg>'


def kranz() -> str:
    return '<svg class="kranz"><use href="#strahlen"/></svg>'


def fit(klasse: str, inhalt: str, gross: float, klein: float) -> str:
    """Text, der von `gross` bis `klein` (pt) so lange schrumpft, bis er in sein Feld passt."""
    return f'<div class="fit {klasse}" data-gross="{gross}" data-klein="{klein}"><div>{inhalt}</div></div>'


FIT_SKRIPT = """<script>
document.fonts.ready.then(() => {
  for (const feld of document.querySelectorAll('.fit')) {
    const text = feld.firstElementChild;
    let pt = +feld.dataset.gross;
    const passt = () => text.scrollHeight <= feld.clientHeight + 1 && text.scrollWidth <= feld.clientWidth + 1;
    text.style.fontSize = pt + 'pt';
    while (!passt() && pt > +feld.dataset.klein) { pt -= .5; text.style.fontSize = pt + 'pt'; }
    if (!passt()) feld.dataset.zuviel = '1';
  }
  document.body.dataset.fertig = '1';
});
</script>"""


CSS = """
@page { size: A4; margin: 0; }
* { box-sizing: border-box; }
html, body { margin: 0; padding: 0; }
body { font-family: "Barlow", "Segoe UI", Arial, sans-serif; font-weight: 500; color: #121118;
       -webkit-print-color-adjust: exact; print-color-adjust: exact; }
b { font-weight: 700; }
.ic { width: 1em; height: 1em; display: block; flex: none; }
.seite { width: 210mm; height: 297mm; position: relative; page-break-after: always; break-after: page; overflow: hidden; }
.raster { position: absolute; left: 10.5mm; top: 16.5mm; width: 189mm; height: 264mm; display: grid;
          grid-template-columns: repeat(3, 63mm); grid-template-rows: repeat(3, 88mm); }
.schnitt { position: absolute; background: #777; }
.seitenfuss { position: absolute; left: 10.5mm; right: 10.5mm; bottom: 6mm; font-size: 7pt; color: #888;
              display: flex; justify-content: space-between; }

/* Karte: farbiger Kopf mit Symbol, Inhalt, kleine Nummer */
.karte { --rand: 0mm; width: calc(63mm + 2 * var(--rand)); height: calc(88mm + 2 * var(--rand)); padding: 0 var(--rand) var(--rand);
         border: 0.15mm solid #c8c8c8; display: flex; flex-direction: column; overflow: hidden; background: #fff; position: relative; }
.kopf { background: var(--farbe); color: var(--tinte); margin: 0 calc(-1 * var(--rand)); display: flex; align-items: center; gap: 1.6mm;
        height: calc(9mm + var(--rand)); padding: var(--rand) calc(4mm + var(--rand)) 0; flex: none; }
.kopf .ic { font-size: 5mm; }
.kopf span { font-family: "Anton"; font-size: 12pt; letter-spacing: .03em; text-transform: uppercase; flex: 1; line-height: 1; }
.kopf small { font-size: 7pt; font-weight: 700; }
.inhalt { flex: 1; min-height: 0; padding: 3mm 4mm 0; display: flex; flex-direction: column; gap: 2mm; }
.fuss { flex: none; font-size: 5.6pt; color: #77747f; padding: 1mm 4mm 1.8mm; display: flex; justify-content: space-between; }
.fit { flex: 1; min-height: 0; min-width: 0; display: flex; }
.fit > div { width: 100%; margin: auto 0; text-wrap: balance; }
.titel { font-family: "Anton"; line-height: 1.2; }
.titel > div, .mitte > div { text-align: center; }
.text { font-weight: 700; line-height: 1.24; }
.hinweis { font-size: 7.6pt; color: #55525e; line-height: 1.25; flex: none; }

/* Marken (Merkmale, Zeichen) */
.marken { flex: none; display: flex; flex-wrap: wrap; gap: 1mm; justify-content: center; padding: 1.6mm 3mm .6mm; }
.marke { display: flex; align-items: center; gap: .9mm; background: var(--farbe); color: var(--tinte); font-weight: 700;
         font-size: 9pt; line-height: 1; border-radius: 1.2mm; padding: 1mm 1.8mm; }
.marke .ic { font-size: 3.6mm; }
.marken.oben { transform: rotate(180deg); padding: .4mm 3mm 1.6mm; }
.drei .marke { font-size: 7.6pt; padding: 1mm 1.3mm; }
.vier { gap: .7mm; padding-left: 2mm; padding-right: 2mm; }
.vier .marke { font-size: 7pt; padding: 1mm; gap: .6mm; }
.vier .marke .ic { font-size: 3mm; }
.marke.ohne { background: none; color: #55525e; border: .25mm solid #a9a6b0; padding: .75mm 1.6mm; }

/* Rollen */
.bild { position: relative; flex: none; height: 36mm; margin: 0 4mm; border-radius: 2mm; overflow: hidden;
        background: color-mix(in srgb, var(--farbe) 26%, white); color: color-mix(in srgb, var(--farbe) 42%, white); }
.kranz { position: absolute; inset: 0; width: 100%; height: 100%; }
.bild img { position: absolute; left: 0; right: 0; bottom: -1mm; margin: auto; height: 36.5mm; }
.bild .ic { position: absolute; inset: 0; margin: auto; font-size: 23mm; color: var(--farbe); }
.roles .inhalt, .animal_roles .inhalt { padding-top: 1.2mm; }

/* Ausreden: Sprechblase und Notfall-Stichworte */
.blase { position: relative; flex: 1; min-height: 0; display: flex; background: color-mix(in srgb, var(--farbe) 20%, white);
         border-radius: 3mm; padding: 2.5mm 3mm; margin-bottom: 3mm; }
.blase::after { content: ""; position: absolute; left: 7mm; bottom: -3.4mm; border: 3.7mm solid transparent; border-bottom: 0;
                border-left-width: 0; border-top-color: color-mix(in srgb, var(--farbe) 20%, white); }
.notfall { flex: none; }
.notfall h4 { font-family: "Anton"; font-weight: 400; font-size: 8pt; letter-spacing: .04em; margin: 0; color: var(--tief); text-transform: uppercase; }
.notfall ol { list-style: none; margin: 0; padding: 0; counter-reset: z; }
.notfall li { counter-increment: z; display: flex; gap: 2mm; align-items: baseline; font-size: 9pt; line-height: 1.15; padding: 1.05mm 0;
              border-bottom: .2mm solid #d9d5dd; }
.notfall li:last-child { border: 0; }
.notfall li::before { content: counter(z); font-family: "Anton"; color: var(--tief); font-size: 10pt; line-height: 1; width: 2mm; flex: none; }

/* Geheimziele, Joker: rundes Symbolfeld */
.rund { flex: none; align-self: center; position: relative; width: 27mm; height: 27mm; border-radius: 50%; overflow: hidden;
        background: color-mix(in srgb, var(--farbe) 24%, white); color: color-mix(in srgb, var(--farbe) 36%, white); }
.rund .ic { position: absolute; inset: 0; margin: auto; font-size: 17mm; color: var(--tief); }
.jokers .titel { flex: 0 0 15mm; }
.jokers .text { font-weight: 500; }
.jokers .hinweis, .material .hinweis { text-align: center; text-wrap: balance; }

/* Aufträge: Bann rot, Pflicht grün */
.regel { flex: 1; min-height: 0; display: flex; flex-direction: column; border-radius: 2mm; padding: 2mm 3mm 1.8mm; border-left: 1.6mm solid var(--ton);
         background: color-mix(in srgb, var(--ton) 11%, white); }
.regel h4 { margin: 0; display: flex; align-items: center; gap: 1.4mm; font-family: "Anton"; font-weight: 400; font-size: 11pt; line-height: 1;
            letter-spacing: .03em; text-transform: uppercase; color: var(--ton); }
.regel h4 .ic { font-size: 4.4mm; }
.regel i { font-style: normal; font-size: 7pt; color: #55525e; }
.bouncer_orders .inhalt { padding: 3mm 3mm 0; }
.bouncer_orders .marke { font-size: 7pt; padding: .8mm 1.4mm; }
.bouncer_orders .marken { min-height: 5mm; }

/* Clubs: dunkle Karte mit Leuchtschild */
.karte.clubs { background: #17151f; color: #f6f2ea; }
.clubs .kopf { background: #17151f; }
.clubs .fuss, .clubs .hinweis { color: #b0b0bc; }
.clubs .inhalt { text-align: center; padding-top: 1mm; }
.clubs .neon { flex: none; width: 100%; height: 25mm; }
.clubs .titel { flex: 0 0 10mm; }
.clubs .hinweis { background: #262431; border-radius: 1.5mm; padding: 1.4mm 2mm; }
.clubs .marke { background: none; border: .25mm solid var(--neon); color: var(--neon); font-size: 7.4pt; padding: .8mm 1.6mm; }

/* Spielmaterial */
.material .rund { width: 23mm; height: 23mm; }
.material .rund .ic { font-size: 14mm; }
.material .titel { flex: 0 0 11mm; }
.material .text { font-weight: 500; }
.liste .titel { flex: 0 0 9mm; }
.liste ul { list-style: none; margin: 0; padding: 0; line-height: 1.22; }
.liste li { padding: 1.3mm 0; border-top: .2mm solid #cfcbd4; text-align: left; }
.codewort .text { font-family: "Anton"; font-weight: 400; }
.geheim .kopf, .geheim .rund { --farbe: #f4d21c; --tief: #7a6500; --tinte: #121118; background: var(--farbe); }
.geheim .rund { background: color-mix(in srgb, var(--farbe) 30%, white); color: color-mix(in srgb, var(--farbe) 50%, white); }

/* Blanko */
.leer .inhalt { justify-content: flex-end; gap: 0; }
.leer .linie { border-bottom: 0.2mm solid #c4c0ca; height: 9mm; }
.leer .hinweis { margin-top: 2.5mm; }
.clubs.leer .linie { border-color: #4a4858; }

/* Rückseiten für den Heimdruck: Rahmen statt Farbfläche, spart Tinte */
.ruecken { width: 63mm; height: 88mm; padding: 2.5mm; background: #fff; position: relative; }
.ruecken .flaeche { width: 100%; height: 100%; border-radius: 2.5mm; border: 1.2mm solid var(--farbe); color: var(--farbe);
                    display: flex; flex-direction: column; align-items: center; justify-content: center; gap: 4mm; position: relative; }
.ruecken .flaeche::before { content: ""; position: absolute; inset: 1mm; border: .3mm solid var(--farbe); border-radius: 1.4mm; }
.ruecken .gross { font-size: 25mm; }
.ruecken .art { font-family: "Anton"; font-size: 21pt; line-height: 1; text-transform: uppercase; }
.logo { font-family: "Anton"; line-height: 1.05; text-align: center; font-size: 13pt; text-transform: uppercase; color: var(--logo, #121118); }
.logo span { display: inline-block; border: .6mm solid var(--stempel, currentColor); color: var(--stempel, currentColor); border-radius: .8mm;
             padding: .5mm 1.6mm .7mm; transform: rotate(-4deg); margin-top: 1mm; }

/* Druckerei: eine Karte pro Seite, 3 mm Beschnitt, vollflächige Farbe */
.beschnitt-seite { width: 69mm; height: 94mm; page-break-after: always; break-after: page; overflow: hidden; }
.beschnitt-seite .karte { --rand: 3mm; border: 0; background-color: #f6f2ea; }
.beschnitt-seite .karte.clubs { background-color: #17151f; }
.voll { width: 69mm; height: 94mm; position: relative; overflow: hidden; background: var(--farbe); color: var(--tinte);
        display: flex; flex-direction: column; align-items: center; justify-content: center; gap: 5mm; --logo: var(--tinte); }
.voll .muster { position: absolute; inset: 0; width: 100%; height: 100%; opacity: .16; }
.voll .innen { position: absolute; inset: 6.5mm; border: .7mm solid var(--tinte); border-radius: 2.5mm; }
.voll .scheibe { position: relative; width: 36mm; height: 36mm; border-radius: 50%; background: var(--tinte); color: var(--farbe);
                 display: flex; align-items: center; justify-content: center; }
.voll .scheibe .ic { font-size: 24mm; }
.voll .art { position: relative; font-family: "Anton"; font-size: 21pt; line-height: 1; text-transform: uppercase; }
.voll .logo { position: relative; }
@media screen { body { background: #ddd; } .seite, .beschnitt-seite { background: #fff; margin: 0 auto 8mm; box-shadow: 0 1mm 4mm #0003; } }
"""


# ---------- Karten ----------

def tief(farbe: str) -> str:
    """Dunklerer Ton der Kartenfarbe für Schrift und Symbole auf Weiß."""
    return "#" + "".join(f"{int(int(farbe[i:i + 2], 16) * 0.68):02x}" for i in (1, 3, 5))


def farben(farbe: str) -> str:
    tinte = NACHT if dunkel_auf(farbe) else "#ffffff"
    return f"--farbe:{farbe};--tinte:{tinte};--tief:{tief(farbe)}"


def marken_html(marken: list[str], symbole: dict[str, str], oben: bool = False) -> str:
    """Marken unten auf der Karte; `oben` kopfüber, damit der Türsteher gegenüber sie lesen kann."""
    teile = [f'<span class="marke{" ohne" if m == OHNE_MERKMAL else ""}">{symbol(symbole[m]) if m in symbole else ""}'
             f'{html.escape(m)}</span>' for m in marken]
    klassen = "marken" + (" oben" if oben else "") + {3: " drei", 4: " vier"}.get(len(marken), "")
    return f'<div class="{klassen}">{"".join(teile)}</div>'


def portraet(rollen_id: str) -> str | None:
    pfad = PORTRAETS / f"{rollen_id}.png"
    return pfad.resolve().as_uri() if rollen_id and pfad.exists() else None


def rollenbild(rollen_id: str, merkmal: str | None) -> str:
    """Figur aus dem Spiel, sonst groß das Symbol des ersten Merkmals."""
    bild = portraet(rollen_id)
    motiv = f'<img src="{bild}" alt="">' if bild else symbol(merkmal or "player")
    return f'<div class="bild">{kranz()}{motiv}</div>'


def rund(name: str) -> str:
    return f'<div class="rund">{kranz()}{symbol(name)}</div>'


@lru_cache(maxsize=None)
def schilder() -> dict[str, dict]:
    daten = json.loads((ROOT / "game" / "data" / "clubs" / "looks.json").read_text(encoding="utf-8"))
    return {x["club"]: x for x in daten["looks"]}


def leuchten(form: str, farbe: str, dicke: float) -> str:
    """Neonlinie: der Schein sind breite, fast durchsichtige Linien, damit das PDF Vektoren behält."""
    return "".join(f'<g fill="none" stroke="{farbe}" stroke-width="{dicke * mal:.1f}" stroke-opacity="{deckkraft}" '
                   f'stroke-linejoin="round" stroke-linecap="round">{form}</g>'
                   for mal, deckkraft in ((5, .10), (3, .20), (1, 1)))


def schrift_auf_schwarz(farbe: str) -> str:
    """Dunkle Neonfarben (Blau, Rot) so weit aufhellen, dass man sie auf der schwarzen Karte lesen kann."""
    if dunkel_auf(farbe):
        return farbe
    return "#" + "".join(f"{int(int(farbe[i:i + 2], 16) * .6 + 255 * .4):02x}" for i in (1, 3, 5))


def neon(club_id: str) -> tuple[str, str]:
    """Leuchtschild des Clubs wie über der Tür im Spiel (looks.json) und seine Schriftfarbe."""
    look = schilder().get(club_id)
    if look is None:
        return "", "#ff5fa2"
    schrift, rahmen = schrift_auf_schwarz("#" + look["primary"]), schrift_auf_schwarz("#" + look["secondary"])
    wort = look["sign"]["de"]
    breiten = [p[0] for zug in look["icon"] for p in zug]
    mitte = (max(breiten) + min(breiten)) / 2
    zuege = "".join("M" + "L".join(f"{34 + (x - mitte) * 5:.1f} {48 - y * 5:.1f}" for x, y in zug) for zug in look["icon"])
    groesse = min(32, 210 / len(wort))
    text = (f'<text x="118" y="{33 + groesse * .42:.1f}" text-anchor="middle" font-family="Anton" font-size="{groesse:.1f}" '
            'letter-spacing=".5"')
    schein = "".join(f'{text} fill="none" stroke="{schrift}" stroke-width="{d}" stroke-opacity="{o}" '
                     f'stroke-linejoin="round">{html.escape(wort)}</text>' for d, o in ((9, .10), (5, .18)))
    bild = ('<svg class="neon" viewBox="0 0 190 66">'
            + leuchten('<rect x="8" y="8" width="174" height="50" rx="4"/>', rahmen, 2)
            + leuchten(f'<path d="{zuege}"/>', rahmen, 2.4)
            + f'{schein}{text} fill="{schrift}">{html.escape(wort)}</text></svg>')
    return bild, schrift


# ---------- Rückseiten ----------

LOGO = '<div class="logo">Kommst hier<br><span>nicht rein</span></div>'


def ruecken(stapel: str, name: str, farbe: str) -> str:
    """Heimdruck: farbiger Rahmen und Schrift statt vollflächiger Farbe, das spart Tinte."""
    return (f'<div class="ruecken" style="{farben(farbe)}"><div class="flaeche">{symbol(STAPEL_SYMBOL[stapel], "gross")}'
            f'<div class="art">{html.escape(name)}</div>{LOGO}</div></div>')


def ruecken_voll(stapel: str, name: str, farbe: str) -> str:
    """Druckerei: vollflächig mit 3 mm Beschnitt und einem Muster aus dem Symbol des Stapels."""
    zeichen = STAPEL_SYMBOL[stapel]
    muster = "".join(f'<use href="#i-{zeichen}" x="{x * 11.5 - 3 + (y % 2) * 5.75:.2f}" y="{y * 10.5 - 2:.2f}" width="6" height="6"/>'
                     for y in range(10) for x in range(7))
    return (f'<div class="beschnitt-seite"><div class="voll" style="{farben(farbe)}"><svg class="muster" viewBox="0 0 69 94">{muster}</svg>'
            f'<div class="innen"></div><div class="scheibe">{symbol(zeichen)}</div><div class="art">{html.escape(name)}</div>{LOGO}</div></div>')
