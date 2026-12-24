#!/usr/bin/env python3
"""Karten-Linter (Umsetzungsplan 0.7, Konzept 13.7): prüft die Kartendaten in game/data/ vor jedem Build.

    python3 tools/karten_linter.py              # Fehler -> Exit 1, Warnungen nur anzeigen
    python3 tools/karten_linter.py --strict     # auch Warnungen -> Exit 1
    python3 tools/karten_linter.py --data pfad  # anderer data/-Ordner (Tests, Workshop-Decks)

Fehler: Aufbau (wie core/Cards/CardJson.cs), doppelte IDs und Texte, fehlende Sprache, Textlänge über der Kartenbox,
unbekannte Tags, Club-Ausschlüsse ohne erlaubten Auftrag, deutsche Anführungszeichen ohne Gegenstück.
Außerdem: Rollen-Props in game/data/props/props.json, genug Karten für eine Runde mit 8 Spielern (volles Deck:
Fehler, Stream-Safe-Deck: Warnung), genug Tier-Rollen für den Zoo. `--umfang` zeigt den Stand zum Start-Umfang.
Warnungen: fast gleiche Texte, Marken- und Promi-Namen (tools/karten_sperrliste.txt), Stilmuster aus humanizer-de
(Gedankenstrich-Pointen, "nicht nur ... sondern auch", KI-Markerwörter), Tag-Regeln ohne passende Rolle.
Nur Standardbibliothek, läuft mit Python 3.10+ in CI, Cloud und auf dem Spiele-PC.
"""
from __future__ import annotations

import argparse
import difflib
import json
import re
import sys
import unicodedata
from dataclasses import dataclass, field
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
DATA = ROOT / "game" / "data"
SPERRLISTE = Path(__file__).resolve().parent / "karten_sperrliste.txt"

LANGS = ("de", "en")

# Datei, Deck-Name und ID-Präfix je Kartentyp (wie CardJson.DeckFiles)
DECKS = {
    "roles": ("roles.json", "role."),
    "excuses": ("excuses.json", "excuse."),
    "secret_goals": ("secret_goals.json", "goal."),
    "bouncer_orders": ("bouncer_orders.json", "order."),
    "jokers": ("jokers.json", "joker."),
}

# Ziel für den Papier-Test (Umsetzungsplan 0P.1) und den Prototyp (1.13); nur Hinweis
ZIEL_PAPIERTEST = {"roles": 40, "excuses": 40, "secret_goals": 20, "bouncer_orders": 15, "jokers": 6}
# Start-Umfang (Konzept 4, Umsetzungsplan 5.2); nur Hinweis mit Fortschritt
ZIEL_START = {"roles": 300, "excuses": 200, "secret_goals": 80, "bouncer_orders": 60, "jokers": 20}

# Was eine Runde mit 8 Spielern (7 Gäste) ohne Wiederholung braucht (core/Match/MatchEngine.cs: je Gast eine Rolle,
# zwei Ausreden zur Wahl, ein Geheimziel; ein Auftrag plus zwei Köder). Gilt für das volle Deck (Fehler) und das
# Stream-Safe-Deck (Warnung). Der Zoo teilt nur Rollen mit dem Tag „animal“ aus.
GAESTE_MAX = 7
MINDEST_RUNDE = {"roles": GAESTE_MAX, "excuses": 2 * GAESTE_MAX, "secret_goals": GAESTE_MAX, "bouncer_orders": 3, "jokers": 1}
ZOO_CLUB = "club.zoo_after_hours"

# Rollen-Props, die in game/data/props/props.json stehen müssen (Umsetzungsplan 3.2); Körper folgen später
PROP_ARTEN = ("hat", "glasses", "accessory")

# Höchstlänge in Zeichen je Textfeld, passend zur Kartenbox (Entwurf, mit dem Karten-Layout in Phase 1 abgleichen)
MAX_LEN = {
    "role": 52,
    "excuse": 64,
    "emergency": 50,
    "goal": 80,
    "rule": 60,
    "joker_title": 28,
    "joker_text": 110,
    "club_name": 24,
    "club_rule": 72,
    "codeword": 20,
}

PROP_SLOTS = {"body", "hat", "glasses", "accessory"}
# Tag folgt Prop (FORMAT.md): Diese Props sitzen im Hut- bzw. Brillen-Socket, zählen aber nicht als Hut bzw. Brille.
KEIN_HUT = {"headphones", "cat_ears", "bunny_ears", "devil_horns", "sweatband", "halo", "visor_helmet"}
KEINE_BRILLE = {"eye_patch", "eye_mask"}
# Props, die immer ein weiteres Tag mit sich bringen (dasselbe Headset verdeckt bei jeder Rolle das Gesicht).
PROP_ERZWINGT = {"vr_headset": "mask"}
EFFECTS = {"bribe", "know_the_boss", "cut_in_line", "identity_theft", "raid", "silent_film", "slow_motion", "second_chance"}

# Stilmuster aus humanizer-de (marmbiz/humanizer-de, references/patterns.md, assets/checkliste-ki-tells.md),
# auf Kartentexte zugeschnitten: kurze Sätze, gesprochene Sprache, keine Werbesprache.
KI_MARKER_DE = [
    "eintauchen", "nahtlos", "beleuchten", "spannend", "entscheidend", "vielfältig", "atemberaubend",
    "einzigartig", "unvergesslich", "ultimativ", "zusammenspiel", "landschaft", "facettenreich",
    "maßgeschneidert", "bahnbrechend", "revolutionär", "darüber hinaus", "des weiteren", "zudem",
]
KI_MARKER_EN = [
    "delve", "seamless", "tapestry", "testament", "vibrant", "elevate", "unleash", "embark", "realm",
    "furthermore", "moreover", "ultimate", "unforgettable", "game-changer", "in conclusion", "nestled",
]


@dataclass
class Bericht:
    fehler: list[str] = field(default_factory=list)
    warnungen: list[str] = field(default_factory=list)
    hinweise: list[str] = field(default_factory=list)

    def f(self, wo: str, text: str) -> None:
        self.fehler.append(f"FEHLER   {wo}: {text}")

    def w(self, wo: str, text: str) -> None:
        self.warnungen.append(f"WARNUNG  {wo}: {text}")


@dataclass
class Text:
    """Ein Kartentext mit Fundstelle, für Längen-, Duplikat- und Stilprüfung."""
    wo: str
    art: str
    lang: str
    text: str


def lade_json(pfad: Path, b: Bericht) -> dict | None:
    try:
        with pfad.open(encoding="utf-8") as f:
            daten = json.load(f)
    except FileNotFoundError:
        b.f(pfad.name, "Datei fehlt")
        return None
    except json.JSONDecodeError as e:
        b.f(pfad.name, f"kein gültiges JSON (Zeile {e.lineno}: {e.msg})")
        return None
    if not isinstance(daten, dict):
        b.f(pfad.name, "oberste Ebene ist kein Objekt")
        return None
    return daten


def lokal(obj: dict, feld: str, wo: str, art: str, b: Bericht, texte: list[Text]) -> None:
    wert = obj.get(feld)
    if not isinstance(wert, dict):
        b.f(wo, f"„{feld}“ fehlt (Objekt mit de und en)")
        return
    for lang in LANGS:
        t = wert.get(lang)
        if not isinstance(t, str) or not t.strip():
            b.f(wo, f"„{feld}.{lang}“ fehlt oder ist leer")
            continue
        texte.append(Text(wo, art, lang, t))
    for extra in set(wert) - set(LANGS):
        b.w(wo, f"„{feld}“ hat eine unbekannte Sprache „{extra}“")


def liste(obj: dict, feld: str, wo: str, b: Bericht, pflicht: bool = True) -> list[str]:
    wert = obj.get(feld)
    if wert is None and not pflicht:
        return []
    if not isinstance(wert, list) or not all(isinstance(x, str) and x.strip() for x in wert):
        b.f(wo, f"„{feld}“ muss eine Liste aus Texten sein")
        return []
    if len(set(wert)) != len(wert):
        b.f(wo, f"„{feld}“ enthält Doppelte")
    return wert


def stream_safe(karte: dict, wo: str, b: Bericht) -> None:
    if not isinstance(karte.get("stream_safe"), bool):
        b.f(wo, "„stream_safe“ fehlt (true oder false)")


def pruefe_deck(name: str, daten: dict, b: Bericht, texte: list[Text], ids: set[str], tags: dict) -> list[dict]:
    datei, praefix = DECKS[name]
    if daten.get("deck") != name:
        b.f(datei, f"„deck“ ist „{daten.get('deck')}“, erwartet „{name}“")
    karten = daten.get("cards")
    if not isinstance(karten, list) or not karten:
        b.f(datei, "Liste „cards“ fehlt oder ist leer")
        return []
    gute = []
    for i, karte in enumerate(karten):
        wo = f"{datei}[{i}]"
        if not isinstance(karte, dict):
            b.f(wo, "Karte ist kein Objekt")
            continue
        kid = karte.get("id")
        if not isinstance(kid, str) or not kid.strip():
            b.f(wo, "„id“ fehlt")
            continue
        wo = f"{datei} {kid}"
        if not kid.startswith(praefix):
            b.f(wo, f"ID beginnt nicht mit „{praefix}“")
        if not re.fullmatch(r"[a-z]+\.[a-z0-9_]+", kid):
            b.f(wo, "ID nur aus Kleinbuchstaben, Ziffern und _ (z. B. role.penguin_tux)")
        if kid in ids:
            b.f(wo, "doppelte ID")
        ids.add(kid)
        stream_safe(karte, wo, b)

        if name == "roles":
            lokal(karte, "text", wo, "role", b, texte)
            for tag in liste(karte, "tags", wo, b):
                if tag not in tags["role_tags"]:
                    b.f(wo, f"Rollen-Tag „{tag}“ steht nicht in tags.json")
            props = karte.get("props", {})
            if not isinstance(props, dict):
                b.f(wo, "„props“ ist kein Objekt")
            else:
                for slot, wert in props.items():
                    if slot not in PROP_SLOTS:
                        b.f(wo, f"unbekannter Prop-Socket „{slot}“ (erlaubt: {', '.join(sorted(PROP_SLOTS))})")
                    if not isinstance(wert, str) or not re.fullmatch(r"[a-z0-9_]+", wert or ""):
                        b.f(wo, f"Prop „{slot}“ muss eine ID aus Kleinbuchstaben sein")
        elif name == "excuses":
            lokal(karte, "text", wo, "excuse", b, texte)
            notfall = karte.get("emergency")
            if not isinstance(notfall, dict):
                b.f(wo, "„emergency“ fehlt (Objekt mit de und en)")
            else:
                for lang in LANGS:
                    stichworte = notfall.get(lang)
                    if not isinstance(stichworte, list) or len(stichworte) != 3 or not all(isinstance(s, str) and s.strip() for s in stichworte):
                        b.f(wo, f"„emergency.{lang}“ braucht genau 3 Notfall-Stichworte")
                        continue
                    for n, s in enumerate(stichworte, 1):
                        texte.append(Text(f"{wo} Stichwort {n}", "emergency", lang, s))
        elif name == "secret_goals":
            lokal(karte, "text", wo, "goal", b, texte)
        elif name == "bouncer_orders":
            for regel in ("ban", "duty"):
                r = karte.get(regel)
                rwo = f"{wo} {regel}"
                if not isinstance(r, dict):
                    b.f(wo, f"Regel „{regel}“ fehlt")
                    continue
                lokal(r, "text", rwo, "rule", b, texte)
                check = r.get("check")
                if check == "tag":
                    if r.get("tag") not in tags["role_tags"]:
                        b.f(rwo, f"prüft Tag „{r.get('tag')}“, das nicht in tags.json steht")
                elif check == "group":
                    if "tag" in r:
                        b.w(rwo, "„tag“ wird bei check=group ignoriert")
                else:
                    b.f(rwo, f"„check“ ist „{check}“, erlaubt sind tag und group")
            for tag in liste(karte, "tags", wo, b, pflicht=False):
                if tag not in tags["order_tags"]:
                    b.f(wo, f"Auftrags-Tag „{tag}“ steht nicht in tags.json")
        elif name == "jokers":
            lokal(karte, "title", wo, "joker_title", b, texte)
            lokal(karte, "text", wo, "joker_text", b, texte)
            if karte.get("effect") not in EFFECTS:
                b.f(wo, f"unbekannte Wirkung „{karte.get('effect')}“ (erlaubt: {', '.join(sorted(EFFECTS))})")
        gute.append(karte)
    return gute


def pruefe_clubs(daten: dict, b: Bericht, texte: list[Text], tags: dict, auftraege: list[dict]) -> None:
    clubs = daten.get("clubs")
    if not isinstance(clubs, list) or not clubs:
        b.f("clubs.json", "Liste „clubs“ fehlt oder ist leer")
        return
    ids: set[str] = set()
    for i, club in enumerate(clubs):
        cid = club.get("id") if isinstance(club, dict) else None
        wo = f"clubs.json {cid or f'[{i}]'}"
        if not isinstance(cid, str) or not cid.startswith("club."):
            b.f(wo, "„id“ fehlt oder beginnt nicht mit „club.“")
            continue
        if cid in ids:
            b.f(wo, "doppelte Club-ID")
        ids.add(cid)
        lokal(club, "name", wo, "club_name", b, texte)
        lokal(club, "rule", wo, "club_rule", b, texte)
        woerter = club.get("codewords")
        if woerter is not None:
            if not isinstance(woerter, list) or not woerter:
                b.f(wo, "„codewords“ muss eine nicht leere Liste sein")
            else:
                for j, w in enumerate(woerter):
                    lokal({"codeword": w}, "codeword", f"{wo} codewords[{j}]", "codeword", b, texte)
        if cid == "club.secret_cellar" and (not isinstance(woerter, list) or len(woerter) < 5):
            b.f(wo, "Geheimbund-Keller braucht mindestens 5 Codewörter")
        aus = liste(club, "excludes_order_tags", wo, b, pflicht=False)
        for tag in aus:
            if tag not in tags["order_tags"]:
                b.f(wo, f"Ausschluss-Tag „{tag}“ steht nicht in tags.json")
        erlaubt = [a for a in auftraege if not set(a.get("tags", [])) & set(aus)]
        if auftraege and not erlaubt:
            b.f(wo, "kein Türsteher-Auftrag ist in diesem Club erlaubt")
        elif auftraege and len(erlaubt) < 5:
            b.w(wo, f"nur {len(erlaubt)} Aufträge erlaubt, Wiederholungen werden schnell auffallen")
    if not any(isinstance(c, dict) and c.get("prototype") is True for c in clubs):
        b.w("clubs.json", "kein Club mit „prototype“: true")


def norm(text: str) -> str:
    t = unicodedata.normalize("NFKC", text).casefold()
    return re.sub(r"[^\w]+", " ", t).strip()


def lade_sperrliste() -> list[str]:
    if not SPERRLISTE.exists():
        return []
    worte = []
    for zeile in SPERRLISTE.read_text(encoding="utf-8").splitlines():
        zeile = zeile.split("#", 1)[0].strip()
        if zeile:
            worte.append(zeile)
    return worte


def pruefe_texte(texte: list[Text], b: Bericht) -> None:
    sperr = [(w, re.compile(r"(?<!\w)" + re.escape(w) + r"(?!\w)", re.IGNORECASE)) for w in lade_sperrliste()]
    gesehen: dict[tuple[str, str, str], str] = {}
    for t in texte:
        s = t.text
        if s != s.strip() or "  " in s:
            b.f(t.wo, f"überflüssige Leerzeichen in „{s}“ ({t.lang})")
        if len(s) > MAX_LEN[t.art]:
            b.f(t.wo, f"{t.lang} ist {len(s)} Zeichen lang, Kartenbox fasst {MAX_LEN[t.art]}: „{s}“")
        # Duplikate je Sprache und Feldart; Notfall-Stichworte dürfen sich zwischen Karten nicht wiederholen
        schluessel = (t.art if t.art != "joker_title" else "joker_title", t.lang, norm(s))
        if schluessel in gesehen and gesehen[schluessel] != t.wo:
            b.f(t.wo, f"gleicher Text wie {gesehen[schluessel]}: „{s}“")
        gesehen.setdefault(schluessel, t.wo)

        if t.lang == "de":
            if '"' in s:
                b.f(t.wo, f"gerade Anführungszeichen im Deutschen, bitte „…“: „{s}“")
            if s.count("„") != s.count("“"):
                b.f(t.wo, f"„ und “ passen nicht zusammen (humanizer-de Muster 46): „{s}“")
            if "”" in s:
                b.f(t.wo, f"englisches Schlusszeichen ” im Deutschen (humanizer-de Muster 46): „{s}“")
            marker = KI_MARKER_DE
        else:
            marker = KI_MARKER_EN
        if re.search(r"\s[–—]\s|—", s):
            b.w(t.wo, f"Gedankenstrich als Pointe (humanizer Muster 16), lieber Punkt oder Komma: „{s}“")
        if re.search(r"\bnicht nur\b.*\bsondern auch\b|\bnot only\b.*\bbut also\b", s, re.IGNORECASE):
            b.w(t.wo, f"„nicht nur … sondern auch“ (humanizer Muster 8): „{s}“")
        tief = s.casefold()
        for m in marker:
            if re.search(r"(?<!\w)" + re.escape(m) + r"(?!\w)", tief):
                b.w(t.wo, f"KI-Markerwort „{m}“ (humanizer Muster 64): „{s}“")
        if s.count("!") > 1:
            b.w(t.wo, f"mehr als ein Ausrufezeichen: „{s}“")
        if any(unicodedata.category(c) == "So" for c in s):
            b.w(t.wo, f"Emoji oder Symbol im Kartentext: „{s}“")
        for wort, muster in sperr:
            if muster.search(s):
                b.w(t.wo, f"Marken- oder Promi-Name „{wort}“ (Konzept 4: keine echten Personen und Marken): „{s}“")

    # Fast gleiche Texte (gleiche Feldart und Sprache): Hinweis für Sebastian, kein Fehler
    for art in ("role", "excuse", "goal", "rule"):
        for lang in LANGS:
            gruppe = [t for t in texte if t.art == art and t.lang == lang]
            for i, a in enumerate(gruppe):
                for c in gruppe[i + 1:]:
                    if a.wo.split()[1:2] == c.wo.split()[1:2]:
                        continue
                    q = difflib.SequenceMatcher(None, norm(a.text), norm(c.text)).ratio()
                    if 0.85 <= q < 1.0:
                        b.w(c.wo, f"fast gleich wie {a.wo} ({q:.0%}, {lang}): „{c.text}“ / „{a.text}“")


def pruefe_tag_abdeckung(rollen: list[dict], auftraege: list[dict], b: Bericht) -> None:
    vorhanden = {t for r in rollen for t in r.get("tags", []) if isinstance(t, str)}
    for a in auftraege:
        for regel in ("ban", "duty"):
            r = a.get(regel)
            if isinstance(r, dict) and r.get("check") == "tag" and r.get("tag") not in vorhanden:
                b.w(f"bouncer_orders.json {a.get('id')} {regel}", f"keine Rolle hat das Tag „{r.get('tag')}“, die Regel greift nie")


def pruefe_props(rollen: list[dict], data: Path, b: Bericht) -> None:
    """Jedes Prop einer Rollenkarte muss in props.json stehen, mit passender Art. Körper: nur Hinweis, solange es keine gibt."""
    pfad = data / "props" / "props.json"
    if not pfad.exists():
        return
    katalog = lade_json(pfad, b) or {}
    bekannt = {(p.get("kind"), p.get("id")) for p in katalog.get("props", []) if isinstance(p, dict)}
    koerper_fehlen: set[str] = set()
    for r in rollen:
        props = r.get("props")
        if not isinstance(props, dict):
            continue
        for art, pid in props.items():
            if art in PROP_ARTEN and (art, pid) not in bekannt:
                b.f(f"roles.json {r.get('id')}", f"Prop „{pid}“ ({art}) fehlt in props/props.json")
            elif art == "body" and ("body", pid) not in bekannt:
                koerper_fehlen.add(pid)
    if koerper_fehlen:
        b.hinweise.append(f"HINWEIS  props.json: {len(koerper_fehlen)} Körper noch ohne Modell ({', '.join(sorted(koerper_fehlen))})")


def pruefe_figuren(rollen: list[dict], data: Path, b: Bericht) -> None:
    """figures.json (Haut, Frisur, Kleidung): nur Rollen, die es gibt, und nur Modelle, die im Katalog stehen. Rolle ohne
    eigenen Körper und ohne Eintrag bekommt im Spiel ein Alltagsaussehen, deshalb hier nur eine Warnung."""
    pfad = data / "props" / "figures.json"
    if not pfad.exists():
        return
    daten = lade_json(pfad, b) or {}
    katalog = lade_json(data / "props" / "props.json", b) or {}
    bekannt = {(p.get("kind"), p.get("id")) for p in katalog.get("props", []) if isinstance(p, dict)}
    ids = {r.get("id") for r in rollen}
    figuren = daten.get("figures", {})
    for rid, figur in figuren.items():
        wo = f"figures.json {rid}"
        if rid not in ids:
            b.f(wo, "gehört zu keiner Rolle in roles.json")
        if figur.get("skin") not in daten.get("skins", {}):
            b.f(wo, f"Hautton „{figur.get('skin')}“ steht nicht unter skins")
        if "hair" in figur and figur.get("hair_color") not in daten.get("hair_colors", {}):
            b.f(wo, f"Haarfarbe „{figur.get('hair_color')}“ steht nicht unter hair_colors")
        for art in ("hair", "beard", "outfit"):
            if art in figur and (art, figur[art]) not in bekannt:
                b.f(wo, f"„{figur[art]}“ ({art}) fehlt in props/props.json")
    for r in rollen:
        if r.get("id") not in figuren and "body" not in (r.get("props") or {}):
            b.w(f"roles.json {r.get('id')}", "ohne eigenen Körper und ohne Aussehen in props/figures.json")


def pruefe_prop_tags(rollen: list[dict], b: Bericht) -> None:
    """Tag folgt Prop: `hat` genau dann, wenn im Hut-Socket ein echter Hut sitzt, `glasses` ebenso für Brillen."""
    for r in rollen:
        props = r.get("props") if isinstance(r.get("props"), dict) else {}
        tags = r.get("tags") if isinstance(r.get("tags"), list) else []
        wo = f"roles.json {r.get('id')}"
        for tag, socket, ausnahmen in (("hat", "hat", KEIN_HUT), ("glasses", "glasses", KEINE_BRILLE)):
            pid = props.get(socket)
            soll = pid is not None and pid not in ausnahmen
            if tag in tags and not soll:
                grund = f"„{pid}“ zählt nicht als {tag}" if pid else f"kein Prop im Socket „{socket}“"
                b.f(wo, f"Tag „{tag}“, aber {grund} (FORMAT.md: Tag folgt Prop)")
            elif soll and tag not in tags:
                b.f(wo, f"Prop „{pid}“ im Socket „{socket}“, aber kein Tag „{tag}“ (FORMAT.md: Tag folgt Prop)")
        for pid, tag in PROP_ERZWINGT.items():
            if pid in props.values() and tag not in tags:
                b.f(wo, f"Prop „{pid}“ verlangt das Tag „{tag}“")


def pruefe_umfang(karten: dict[str, list[dict]], clubs: dict | None, b: Bericht) -> None:
    """Genug Karten für eine Runde mit 8 Spielern, im vollen und im Stream-Safe-Deck; Zoo braucht genug Tiere."""
    for name, mindest in MINDEST_RUNDE.items():
        alle = karten[name]
        sicher = [k for k in alle if k.get("stream_safe") is True]
        if alle and len(alle) < mindest:
            b.f(DECKS[name][0], f"nur {len(alle)} Karten, eine Runde mit 8 Spielern braucht {mindest}")
        elif alle and len(sicher) < mindest:
            b.w(DECKS[name][0], f"Stream-Safe-Deck hat nur {len(sicher)} Karten, eine Runde mit 8 Spielern braucht {mindest}")
    ids = {c.get("id") for c in (clubs or {}).get("clubs", []) if isinstance(c, dict)}
    if ZOO_CLUB in ids:
        tiere = [r for r in karten["roles"] if "animal" in r.get("tags", [])]
        if len(tiere) < GAESTE_MAX:
            b.f("roles.json", f"nur {len(tiere)} Tier-Rollen, der Zoo braucht {GAESTE_MAX}")
        elif sum(1 for r in tiere if r.get("stream_safe") is True) < GAESTE_MAX:
            b.w("roles.json", f"zu wenige stream-safe Tier-Rollen für den Zoo (mindestens {GAESTE_MAX})")


def linte(data: Path) -> tuple[Bericht, dict[str, int]]:
    b = Bericht()
    texte: list[Text] = []
    ids: set[str] = set()
    tags = lade_json(data / "decks" / "tags.json", b) or {}
    for teil in ("role_tags", "order_tags"):
        if not isinstance(tags.get(teil), dict):
            b.f("tags.json", f"Objekt „{teil}“ fehlt")
            tags[teil] = {}
    karten: dict[str, list[dict]] = {}
    for name, (datei, _) in DECKS.items():
        daten = lade_json(data / "decks" / datei, b)
        karten[name] = pruefe_deck(name, daten, b, texte, ids, tags) if daten is not None else []
    clubs = lade_json(data / "clubs" / "clubs.json", b)
    if clubs is not None:
        pruefe_clubs(clubs, b, texte, tags, karten["bouncer_orders"])
    pruefe_texte(texte, b)
    pruefe_tag_abdeckung(karten["roles"], karten["bouncer_orders"], b)
    pruefe_props(karten["roles"], data, b)
    pruefe_figuren(karten["roles"], data, b)
    pruefe_prop_tags(karten["roles"], b)
    pruefe_umfang(karten, clubs, b)
    anzahl = {name: len(k) for name, k in karten.items()}
    for name, ziel in ZIEL_PAPIERTEST.items():
        if anzahl[name] < ziel:
            b.hinweise.append(f"HINWEIS  {DECKS[name][0]}: {anzahl[name]} Karten, Papier-Test-Ziel {ziel}")
    return b, anzahl


def umfang_bericht(data: Path) -> list[str]:
    """Fortschritt zum Start-Umfang je Stapel, mit Stream-Safe-Anteil (für --umfang)."""
    zeilen = ["| Stapel | Karten | Ziel Start | Stand | davon stream-safe |", "| :--- | ---: | ---: | ---: | ---: |"]
    for name, (datei, _) in DECKS.items():
        pfad = data / "decks" / datei
        karten = json.loads(pfad.read_text(encoding="utf-8")).get("cards", []) if pfad.exists() else []
        sicher = sum(1 for k in karten if isinstance(k, dict) and k.get("stream_safe") is True)
        ziel = ZIEL_START[name]
        zeilen.append(f"| {name} | {len(karten)} | {ziel} | {min(100, round(100 * len(karten) / ziel))} % | {sicher} |")
    return zeilen


def main(argv: list[str] | None = None) -> int:
    p = argparse.ArgumentParser(description="Prüft die Kartendaten in game/data/.")
    p.add_argument("--data", type=Path, default=DATA, help="data/-Ordner mit decks/ und clubs/")
    p.add_argument("--strict", action="store_true", help="Warnungen zählen als Fehler")
    p.add_argument("--umfang", action="store_true", help="nur den Stand zum Start-Umfang als Tabelle ausgeben")
    args = p.parse_args(argv)

    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8")
    if args.umfang:
        print("\n".join(umfang_bericht(args.data)))
        return 0
    b, anzahl = linte(args.data)
    for zeile in b.fehler + b.warnungen + b.hinweise:
        print(zeile)
    summe = ", ".join(f"{n} {name}" for name, n in anzahl.items())
    print(f"Karten-Linter: {summe}; {len(b.fehler)} Fehler, {len(b.warnungen)} Warnungen")
    if b.fehler or (args.strict and b.warnungen):
        print("KARTEN-LINTER FEHLER")
        return 1
    print("KARTEN-LINTER OK")
    return 0


if __name__ == "__main__":
    sys.exit(main())
