#!/usr/bin/env python3
"""Baut Frisuren, Bärte, Kleidung, Handprops und eigene Körper der Rollen als Würfelmodelle (Umsetzungsplan 3.2).

  python3 tools/blockbench/figuren_bauen.py            # alle Modelle und die Einträge in props.json
  python3 tools/blockbench/figuren_bauen.py body_toast # nur einzelne Modelle

Schreibt art/blockbench/<name>.bbmodel und game/assets/models/<name>.glb. Danach Godot importieren lassen. Welche Rolle was
trägt, steht in game/data/decks/roles.json (props) und game/data/props/figures.json (Haut, Haare, Kleidung).

Namen steuern das Spiel: `kleidung…` bekommt die Spielerfarbe, `haar…` die Haarfarbe, `haut…` den Hautton, `oben…` in
Frisuren verschwindet unter einem Hut. Teile mit `arm_r`, `hand_r`, `bein_r`, `schuh_r` (und `_l`) bewegen sich mit dem Körperteil.
"""
from __future__ import annotations

import json
import sys

from bbmodell import ROOT, Modell

SCHWARZ, TINTE, SCHIEFER, STAHL, GRAU, SILBER, HELL, WEISS = "0a0a0e 1c1b24 2e2c3a 4a4858 7a7888 b0b0bc e2e0e6 f6f2ea".split()
HAUT, HAUT2, HAUT3, HAUT4 = "f0c8a0 d6a07a a8724e 6a4430".split()
PINK, MAGENTA, VIOLETT, NEONBLAU, CYAN, NEONGRUEN, NEONGELB, ORANGE = "ff2e88 ff5ad2 b44cff 4a5cff 1ee6ff 3dff8a f6ff3a ff7a1e".split()
ROT, WEINROT, GOLD, GELB, BLAU, MARINE, GRUEN, HELLGRUEN, LILA, ROSA, TWEED, BRAUN = \
    "c8203a 8a1428 e0b030 f4d21c 2f6fd0 2c3a5c 1f8a5a 6ab04a 7a4ab0 f0a0b8 9a7a52 5a3a22".split()
STOFF = WEISS  # Teile in Spielerfarbe: Das Spiel ersetzt die Farbe

MODELLE: dict[str, tuple] = {}


def modell(art: str, id_: str, de: str, en: str, slot: str):
    """Meldet eine Bau-Funktion an; der Name der Datei ist <art>_<id>."""
    def anmelden(funktion):
        MODELLE[f"{art}_{id_}"] = (funktion, art, id_, de, en, slot)
        return funktion
    return anmelden


# ---------- Frisuren (Ursprung = Scheitelmitte, Kopf 6 × 4,5 × 6 darunter) ----------

def frisur(id_: str, de: str, en: str):
    return modell("hair", id_, de, en, "hat_socket")


def kappe(m: Modell, hoch: float = 0.7, tief: float = 2.4, vorn: float = 0.9) -> None:
    """Grundform: Haarkappe oben, Nacken, Seiten bis `tief` unter den Scheitel."""
    m.w("oben_haar", (-3.25, -0.3, -3.25), (3.25, hoch, 3.2), BRAUN)
    m.w("haar_nacken", (-3.25, -tief - 1.2, -3.35), (3.25, -0.2, -2.5), BRAUN)
    m.paar("haar_seite", (-3.35, -tief, -3.2), (-2.95, -0.2, 0.6), BRAUN)
    m.w("oben_haar_stirn", (-3.25, -vorn, 2.7), (3.25, 0.1, 3.35), BRAUN)


@frisur("short", "Kurzhaar", "Short hair")
def _(m):
    kappe(m)


@frisur("buzz", "Stoppelschnitt", "Buzz cut")
def _(m):
    kappe(m, hoch=0.25, tief=1.6, vorn=0.4)


@frisur("side_part", "Seitenscheitel", "Side parting")
def _(m):
    kappe(m, vorn=0.5)
    m.w("oben_haar_tolle", (-2.2, 0.5, -2.6), (3.45, 1.4, 3.5), BRAUN)
    m.w("oben_haar_welle", (0.6, -1.0, 2.8), (3.5, 0.9, 3.7), BRAUN)


@frisur("slick", "Gelfrisur", "Slicked back")
def _(m):
    kappe(m, hoch=0.6, vorn=0.1)
    m.w("oben_haar_glanz", (-1.8, 0.6, -2.8), (1.8, 0.95, 2.6), BRAUN)
    m.w("haar_wulst", (-2.6, -2.8, -3.9), (2.6, -0.8, -3.1), BRAUN)


@frisur("curly", "Locken", "Curls")
def _(m):
    kappe(m, hoch=0.9, tief=2.8)
    for i, (x, z) in enumerate([(-2.6, 1.6), (0, 2.2), (2.6, 1.6), (-2.6, -1.4), (0, -1.6), (2.6, -1.4)]):
        m.w(f"oben_haar_locke_{i}", (x - 1.3, 0.3, z - 1.3), (x + 1.3, 2.0 if i % 2 else 1.6, z + 1.3), BRAUN)
    m.paar("haar_locke_seite", (-4.1, -2.4, -2.4), (-3.0, 0.2, 0.4), BRAUN)


@frisur("afro", "Afro", "Afro")
def _(m):
    kappe(m, hoch=1.0, tief=2.6, vorn=0.7)
    m.w("oben_haar_ball", (-4.3, -0.2, -4.0), (4.3, 2.8, 3.2), BRAUN)
    m.w("oben_haar_krone", (-3.2, 2.6, -3.0), (3.2, 3.8, 2.4), BRAUN)
    m.paar("haar_ball_seite", (-4.5, -2.6, -3.4), (-3.0, 0.4, 1.0), BRAUN)
    m.w("haar_ball_hinten", (-3.4, -3.2, -4.6), (3.4, 0.6, -3.0), BRAUN)


@frisur("long", "Lange Haare", "Long hair")
def _(m):
    kappe(m, tief=4.4)
    m.w("haar_lang", (-3.4, -10.5, -3.9), (3.4, -1, -2.9), BRAUN)
    m.paar("haar_straehne", (-3.7, -7.6, -2.9), (-3.0, -0.3, -0.4), BRAUN)


@frisur("bob", "Bob", "Bob")
def _(m):
    kappe(m, tief=4.6, vorn=1.1)
    m.paar("haar_bob", (-3.8, -5.3, -3.3), (-3.0, -0.2, 1.4), BRAUN)
    m.w("haar_bob_hinten", (-3.6, -5.5, -3.9), (3.6, -0.2, -3.0), BRAUN)


@frisur("ponytail", "Pferdeschwanz", "Ponytail")
def _(m):
    kappe(m, vorn=0.4)
    m.w("haar_gummi", (-0.8, -1.6, -4.1), (0.8, -0.2, -3.2), ROT)
    m.w("haar_schwanz", (-1.1, -7.6, -5.2), (1.1, -0.8, -3.9), BRAUN, dreh=(-22.5, 0, 0), um=(0, -1, -4.2))


@frisur("bun", "Dutt", "Bun")
def _(m):
    kappe(m, vorn=0.6)
    m.w("haar_dutt", (-1.6, -1.6, -5.6), (1.6, 1.4, -3.0), BRAUN)
    m.w("oben_haar_dutt", (-1.4, 0.4, -3.4), (1.4, 2.4, -0.8), BRAUN)


@frisur("pigtails", "Zöpfe", "Pigtails")
def _(m):
    kappe(m)
    m.paar("haar_schleife", (-4.0, -1.8, -1.2), (-3.2, -0.6, 0.2), ROT)
    m.paar("haar_zopf", (-5.0, -6.2, -1.4), (-3.4, -1.0, 0.3), BRAUN, dreh=(0, 0, -22.5), um=(-3.6, -1.2, -0.5))


@frisur("mohawk", "Irokese", "Mohawk")
def _(m):
    m.w("haar_schimmer", (-3.1, -1.8, -3.15), (3.1, -0.2, -2.8), BRAUN)
    for i, h in enumerate((1.8, 2.8, 3.3, 2.7, 1.8)):
        m.w(f"oben_haar_kamm_{i}", (-0.7, -0.2, 1.8 - i * 1.25), (0.7, h, 3.0 - i * 1.25), BRAUN)


@frisur("fringe", "Haarkranz", "Fringe of hair")
def _(m):
    m.w("haar_kranz", (-3.3, -3.6, -3.6), (3.3, -1.2, -2.6), BRAUN)
    m.paar("haar_kranz_seite", (-3.7, -3.0, -3.2), (-2.95, -1.0, 0.4), BRAUN)


@frisur("spiky", "Igelfrisur", "Spiky hair")
def _(m):
    kappe(m, vorn=0.6)
    for i, (x, z, d) in enumerate([(-2, 2, -22.5), (0, 2.4, 0), (2, 2, 22.5), (-2, -0.6, -22.5), (0, -0.2, 0), (2, -0.6, 22.5)]):
        m.w(f"oben_haar_spitze_{i}", (x - 0.7, 0.2, z - 0.7), (x + 0.7, 2.4, z + 0.7), BRAUN, dreh=(0, 0, -d))


@frisur("wild", "Zauselhaar", "Wild hair")
def _(m):
    kappe(m, hoch=1.2, tief=3.8)
    m.paar("haar_zausel", (-5.2, -2.6, -2.6), (-3.0, -0.4, 0.2), BRAUN, dreh=(0, 0, 22.5))
    m.paar("haar_zausel_tief", (-4.8, -4.6, -3.0), (-3.0, -2.8, -0.4), BRAUN)
    m.w("oben_haar_wirbel", (-1.8, 0.8, -2.0), (1.2, 2.6, 0.8), BRAUN, dreh=(0, 22.5, 22.5))
    m.w("haar_zausel_hinten", (-3.8, -5.2, -4.4), (3.8, -0.4, -3.0), BRAUN)


@frisur("topknot", "Haarknoten", "Topknot")
def _(m):
    kappe(m, hoch=0.4, vorn=0.2)
    m.w("oben_haar_band", (-0.8, 0.3, -1.6), (0.8, 1.0, 0.0), WEISS)
    m.w("oben_haar_knoten", (-1.2, 0.9, -2.2), (1.2, 2.6, 0.6), BRAUN)


@frisur("beehive", "Turmfrisur", "Beehive")
def _(m):
    kappe(m, tief=3.0, vorn=1.0)
    m.w("oben_haar_turm_1", (-3.0, 0.5, -3.0), (3.0, 2.6, 2.4), BRAUN)
    m.w("oben_haar_turm_2", (-2.3, 2.5, -2.5), (2.3, 4.4, 1.6), BRAUN)
    m.w("oben_haar_band", (-3.15, 0.5, -3.1), (3.15, 1.2, 2.55), ROSA)
    m.w("haar_rolle", (-3.5, -4.4, -4.0), (3.5, -2.8, -2.8), BRAUN)


# ---------- Bärte und Gesicht (Ursprung = Mitte zwischen den Augen auf der Gesichtsfläche) ----------

def gesicht(id_: str, de: str, en: str):
    return modell("beard", id_, de, en, "glasses_socket")


@gesicht("full", "Vollbart", "Full beard")
def _(m):
    m.w("haar_schnurrbart", (-1.7, -2.1, -0.2), (1.7, -1.3, 0.55), BRAUN)
    m.w("haar_kinn", (-2.95, -4.6, -0.5), (2.95, -2.6, 0.5), BRAUN)
    m.paar("haar_backe", (-3.2, -3.9, -3.2), (-2.75, -0.6, 0.2), BRAUN)


@gesicht("moustache", "Schnurrbart", "Moustache")
def _(m):
    m.w("haar_schnurrbart", (-1.9, -2.2, -0.2), (1.9, -1.3, 0.7), BRAUN)
    m.paar("haar_spitze", (-2.6, -1.9, -0.1), (-1.7, -1.0, 0.5), BRAUN)


@gesicht("goatee", "Kinnbart", "Goatee")
def _(m):
    m.w("haar_schnurrbart", (-1.5, -2.0, -0.2), (1.5, -1.4, 0.45), BRAUN)
    m.w("haar_kinnbart", (-1.1, -5.2, -0.6), (1.1, -3.2, 0.5), BRAUN)


@gesicht("long", "Rauschebart", "Long beard")
def _(m):
    m.w("haar_schnurrbart", (-2.3, -2.3, -0.2), (2.3, -1.3, 0.8), BRAUN)
    m.w("haar_kinn", (-3.0, -5.2, -0.8), (3.0, -2.7, 0.9), BRAUN)
    m.w("haar_bart_mitte", (-2.4, -8.4, -0.6), (2.4, -5.0, 0.9), BRAUN)
    m.w("haar_bart_spitze", (-1.2, -10.2, -0.4), (1.2, -8.2, 0.8), BRAUN)
    m.paar("haar_backe", (-3.25, -4.4, -3.2), (-2.75, -0.6, 0.2), BRAUN)


@gesicht("fangs", "Vampirzähne", "Fangs")
def _(m):
    m.paar("zahn", (-1.5, -3.1, -0.1), (-0.9, -1.9, 0.35), WEISS)
    m.paar("augenbraue", (-2.5, 1.2, -0.2), (-0.7, 1.7, 0.3), SCHWARZ, dreh=(0, 0, -22.5))


@gesicht("braces", "Zahnspange", "Braces")
def _(m):
    m.w("zaehne", (-1.9, -2.7, -0.2), (1.9, -1.7, 0.25), WEISS)
    m.w("spange", (-2.1, -2.35, -0.1), (2.1, -2.05, 0.4), CYAN)
    m.w("ringe", (-2.6, -0.9, -0.2), (-0.6, -0.5, 0.05), LILA)


@gesicht("face_paint", "Pantomimen-Schminke", "Mime make-up")
def _(m):
    m.w("schminke", (-3.05, -4.0, -0.6), (3.05, 1.9, -0.12), WEISS)
    m.paar("auge_schminke", (-2.3, -1.0, -0.2), (-0.9, 1.2, 0.0), SCHWARZ)
    m.w("lippen", (-1.0, -2.6, -0.2), (1.0, -1.9, 0.1), ROT)


@gesicht("clown_nose", "Clownsnase", "Clown nose")
def _(m):
    m.w("schminke_mund", (-2.2, -3.0, -0.3), (2.2, -1.7, 0.05), WEISS)
    m.w("nase", (-1.0, -1.7, 0.0), (1.0, 0.2, 1.8), ROT)
    m.paar("wange", (-2.7, -1.7, -0.2), (-1.7, -0.8, 0.06), ROSA)


@gesicht("scratches", "Blaues Auge", "Black eye")
def _(m):
    m.w("veilchen", (-2.6, -0.7, -0.25), (-0.6, 1.0, -0.06), LILA)
    m.w("pflaster", (0.5, 1.0, -0.2), (2.4, 1.7, 0.1), ROSA, dreh=(0, 0, 22.5))


@gesicht("lipstick", "Lippenstift", "Lipstick")
def _(m):
    m.w("lippen", (-1.1, -2.5, -0.2), (1.1, -1.8, 0.12), ROT)
    m.paar("wimper", (-2.6, 1.0, -0.2), (-0.8, 1.35, 0.15), SCHWARZ)


@gesicht("sunburn", "Sonnenbrand", "Sunburn")
def _(m):
    m.w("brand", (-2.6, -1.4, -0.3), (2.6, -0.4, 0.02), ROT)
    m.w("creme", (-0.7, -1.3, 0.3), (0.7, -0.6, 0.85), WEISS)


# ---------- Kleidung (im Raum des Gast-Grundkörpers, Rumpf x ±4, y 12–21, z ±2,2; Arme x 4–6) ----------

def kleidung(id_: str, de: str, en: str):
    return modell("outfit", id_, de, en, "body")


def rumpf(m, name, farbe, y0=11.8, y1=21.1, dicke=0.25):
    m.w(name, (-4 - dicke, y0, -2.2 - dicke), (4 + dicke, y1, 2.2 + dicke), farbe)


def aermel(m, name, farbe, y0=11.7, y1=20.8, d=0.22):
    m.paar(f"{name}_arm", (-6 - d, y0, -1.4 - d), (-4 + d, y1, 1.4 + d), farbe)


def hosenbeine(m, name, farbe, y0=2, y1=11.4, d=0.2):
    m.paar(f"{name}_bein", (-3 - d, y0, -1.5 - d), (-0.5 + d, y1, 1.5 + d), farbe)


def bluse(m, farbe=WEISS, breit=1.3):
    m.w("hemd", (-breit, 13, 2.2), (breit, 21.1, 2.5), farbe)


def kragen(m, farbe):
    m.paar("kragen", (-2.6, 19.4, 2.3), (-0.4, 21.4, 2.85), farbe, dreh=(0, 0, 22.5))


def rock(m, farbe=STOFF, name="kleidung_rock", y0=6, stufen=3, weit=1.0):
    """Ausgestellter Rock aus Stufen, vom Bund bei y 12,5 nach unten."""
    h = (12.6 - y0) / stufen
    for i in range(stufen):
        b = 4.1 + weit * i
        m.w(f"{name}_{i}", (-b, 12.6 - h * (i + 1), -2.4 - weit * i * 0.8), (b, 12.7 - h * i, 2.4 + weit * i * 0.8), farbe)


@kleidung("suit", "Anzug", "Suit")
def _(m):
    bluse(m)
    m.paar("kleidung_revers", (-2.9, 14.2, 2.3), (-1.0, 21.1, 2.75), STOFF)
    m.paar("revers", (-2.0, 16.6, 2.6), (-1.1, 20.9, 2.95), TINTE)
    m.w("knopf_1", (-0.25, 15.4, 2.4), (0.25, 15.9, 2.7), TINTE)
    m.w("knopf_2", (-0.25, 13.8, 2.4), (0.25, 14.3, 2.7), TINTE)
    m.w("einstecktuch", (2.0, 18.0, 2.4), (3.3, 18.7, 2.8), WEISS)
    m.w("kleidung_saum", (-4.2, 10.6, -2.4), (4.2, 12.2, 2.35), STOFF)


@kleidung("tuxedo", "Smoking", "Tuxedo")
def _(m):
    rumpf(m, "jacke", TINTE, y0=10.8)
    aermel(m, "jacke", TINTE)
    m.w("hemd", (-1.6, 12.6, 2.4), (1.6, 21.2, 2.65), WEISS)
    m.w("kleidung_kummerbund", (-1.7, 11.8, 2.45), (1.7, 13.4, 2.8), STOFF)
    m.paar("revers", (-2.5, 15.0, 2.45), (-1.4, 21.1, 2.85), STAHL)
    m.w("kleidung_tuch", (2.2, 17.8, 2.45), (3.4, 18.6, 2.8), STOFF)


@kleidung("dress", "Kleid", "Dress")
def _(m):
    rock(m)
    m.w("guertel", (-4.2, 12.2, -2.4), (4.2, 13.2, 2.45), TINTE)
    m.w("schnalle", (-0.7, 12.1, 2.3), (0.7, 13.3, 2.7), GOLD)
    m.w("haut_ausschnitt", (-1.6, 19.6, 2.1), (1.6, 21.1, 2.35), HAUT)


@kleidung("gown", "Ballkleid", "Ball gown")
def _(m):
    rock(m, y0=1.2, stufen=4, weit=1.0)
    m.w("saum", (-7.3, 0.8, -5.0), (7.3, 1.7, 5.0), GOLD)
    m.w("schaerpe", (-1.0, 11.6, 2.1), (1.0, 23.0, 2.6), GOLD, dreh=(0, 0, 45), um=(0, 16.6, 2.4))
    m.w("bund", (-4.25, 12.2, -2.45), (4.25, 13.0, 2.45), GOLD)
    m.paar("kleidung_puff_arm", (-6.7, 17.6, -2.0), (-3.9, 21.2, 2.0), STOFF)
    m.paar("handschuh_arm", (-6.15, 11.4, -1.55), (-3.9, 14.8, 1.55), WEISS)


@kleidung("wedding", "Brautkleid", "Wedding dress")
def _(m):
    rumpf(m, "mieder", WEISS, y1=19.4)
    rock(m, WEISS, "tuell", y0=1.2, stufen=4, weit=1.1)
    m.w("kleidung_schleife", (-4.35, 12.0, -2.55), (4.35, 13.0, 2.55), STOFF)
    m.paar("puff_arm", (-6.5, 17.6, -1.9), (-3.9, 21.0, 1.9), WEISS)
    m.w("spitze", (-3.4, 19.0, 2.1), (3.4, 20.2, 2.6), HELL)


@kleidung("apron", "Schürze", "Apron")
def _(m):
    m.w("schuerze_latz", (-2.6, 14, 2.2), (2.6, 19.8, 2.6), WEISS)
    m.w("schuerze", (-4.0, 6.8, 1.9), (4.0, 14.2, 2.7), WEISS)
    m.w("schuerze_band", (-4.3, 13.4, -2.45), (4.3, 14.2, 2.45), HELL)
    m.paar("schuerze_traeger", (-2.4, 19.6, 1.8), (-1.6, 21.4, 2.5), HELL)
    m.w("tasche", (-2.2, 9.4, 2.6), (2.2, 11.8, 2.95), HELL)
    m.w("kleidung_tuch", (-2.0, 20.4, 1.8), (2.0, 21.6, 2.9), STOFF)


@kleidung("dirndl", "Dirndl", "Dirndl")
def _(m):
    rock(m, y0=5)
    m.w("schuerze", (-2.8, 5.2, 3.6), (2.8, 12.6, 4.4), WEISS)
    m.w("mieder", (-4.2, 12.4, -2.4), (4.2, 17.6, 2.45), WEINROT)
    m.w("bluse", (-4.15, 17.4, -2.35), (4.15, 20.4, 2.4), WEISS)
    m.paar("puff_arm", (-6.5, 17.2, -1.9), (-3.9, 20.9, 1.9), WEISS)
    for i in range(3):
        m.w(f"schnuer_{i}", (-1.2, 13.2 + i * 1.4, 2.4), (1.2, 13.7 + i * 1.4, 2.7), GOLD)


@kleidung("lab_coat", "Kittel", "Lab coat")
def _(m):
    aermel(m, "kittel", WEISS)
    m.w("kittel_hinten", (-4.3, 6.4, -2.6), (4.3, 21.2, -1.9), WEISS)
    m.paar("kittel_seite", (-4.35, 6.4, -2.4), (-3.7, 21.1, 2.4), WEISS)
    m.paar("kittel_vorn", (-4.3, 6.4, 1.9), (-1.2, 21.2, 2.6), WEISS)
    m.paar("kittel_revers", (-2.4, 17.0, 2.5), (-1.1, 21.1, 2.95), HELL)
    m.w("stift", (2.2, 17.6, 2.5), (2.6, 19.4, 2.95), ROT)
    m.w("tasche", (1.7, 16.4, 2.5), (3.7, 18.2, 2.8), HELL)


@kleidung("scrubs", "Klinikkleidung", "Scrubs")
def _(m):
    rumpf(m, "kittel", BLAU, y0=10.2)
    m.w("haut_ausschnitt", (-1.0, 19.6, 2.3), (1.0, 21.2, 2.55), HAUT)
    m.w("tasche", (1.0, 15.6, 2.4), (3.4, 17.8, 2.7), MARINE)
    m.w("kreuz_a", (1.8, 16.0, 2.6), (2.6, 17.5, 2.85), WEISS)
    m.w("kreuz_b", (1.45, 16.4, 2.6), (2.95, 17.1, 2.85), WEISS)
    hosenbeine(m, "hose", BLAU)


@kleidung("uniform", "Uniform", "Uniform")
def _(m):
    m.w("krawatte", (-0.6, 14.6, 2.2), (0.6, 20.4, 2.6), TINTE)
    kragen(m, WEISS)
    m.w("guertel", (-4.25, 11.8, -2.45), (4.25, 13.0, 2.45), TINTE)
    m.w("schnalle", (-0.8, 11.7, 2.35), (0.8, 13.1, 2.7), GOLD)
    m.w("abzeichen", (1.8, 17.2, 2.2), (3.2, 18.8, 2.6), GELB)
    m.paar("schulterklappe_arm", (-6.1, 20.3, -1.2), (-4.0, 21.0, 1.2), GOLD)
    m.paar("knopf", (-1.7, 15.2, 2.2), (-1.2, 15.7, 2.5), GOLD)


@kleidung("hivis", "Warnweste", "High-vis vest")
def _(m):
    m.w("weste_hinten", (-4.3, 11.6, -2.6), (4.3, 21.2, -2.0), ORANGE)
    m.paar("weste_vorn", (-4.3, 11.6, 1.9), (-0.7, 21.2, 2.6), ORANGE)
    m.paar("weste_seite", (-4.35, 11.6, -2.4), (-3.8, 17.6, 2.4), ORANGE)
    m.paar("streifen_vorn", (-4.4, 14.0, 2.3), (-0.65, 15.2, 2.75), HELL)
    m.w("streifen_hinten", (-4.4, 14.0, -2.75), (4.4, 15.2, -2.3), HELL)
    m.paar("streifen_hoch", (-3.2, 15.0, 2.4), (-2.2, 21.3, 2.7), HELL)


@kleidung("firefighter", "Feuerwehrjacke", "Turnout coat")
def _(m):
    rumpf(m, "jacke", MARINE, y0=9.6)
    aermel(m, "jacke", MARINE)
    m.w("streifen_a", (-4.4, 11.2, -2.6), (4.4, 12.4, 2.6), GELB)
    m.w("streifen_b", (-4.4, 16.4, -2.6), (4.4, 17.4, 2.6), GELB)
    m.paar("streifen_arm", (-6.35, 13.4, -1.75), (-3.9, 14.6, 1.75), GELB)
    m.w("kleidung_kragen", (-2.8, 20.2, -2.0), (2.8, 21.8, 2.7), STOFF)
    m.w("verschluss", (-0.4, 9.7, 2.4), (0.4, 20.6, 2.75), SILBER)


@kleidung("overalls", "Latzhose", "Dungarees")
def _(m):
    hosenbeine(m, "latz", BLAU)
    m.w("latz_bund", (-4.2, 10.4, -2.4), (4.2, 13.4, 2.4), BLAU)
    m.w("latz", (-2.8, 13.2, 2.0), (2.8, 18.4, 2.55), BLAU)
    m.paar("traeger", (-2.7, 18.0, 2.0), (-1.7, 21.3, 2.5), BLAU)
    m.paar("traeger_hinten", (-2.7, 13.2, -2.5), (-1.7, 21.3, -2.0), BLAU)
    m.paar("knopf", (-2.5, 17.5, 2.5), (-1.9, 18.1, 2.8), GOLD)
    m.w("tasche", (-1.5, 14.6, 2.5), (1.5, 16.8, 2.8), MARINE)
    m.w("werkzeug", (3.4, 9.0, 1.4), (4.6, 12.4, 2.6), GRAU)


@kleidung("sport", "Trikot", "Sports kit")
def _(m):
    m.paar("streifen_arm", (-6.2, 11.8, -0.4), (-5.9, 20.6, 0.4), WEISS)
    m.paar("streifen", (-4.2, 12.0, -0.5), (-3.9, 20.8, 0.5), WEISS)
    m.w("brust", (-4.1, 16.6, 2.0), (4.1, 17.8, 2.4), WEISS)
    m.paar("kleidung_shorts_bein", (-3.6, 7.4, -1.9), (-0.2, 11.8, 1.9), STOFF)
    m.paar("haut_bein", (-3.05, 3.8, -1.55), (-0.45, 7.8, 1.55), HAUT)
    m.paar("socke_bein", (-3.1, 1.9, -1.6), (-0.4, 4.0, 1.6), WEISS)


@kleidung("swim", "Badesachen", "Swimwear")
def _(m):
    m.paar("haut_arm", (-6.1, 11.4, -1.5), (-3.95, 20.7, 1.5), HAUT)
    m.paar("haut_bein", (-3.1, 1.9, -1.6), (-0.4, 9.6, 1.6), HAUT)
    m.paar("haut_schuh", (-3.3, -0.05, -1.8), (-0.2, 2.1, 2.7), HAUT)
    m.w("kleidung_bund", (-3.7, 9.4, -2.1), (3.7, 12.1, 2.1), STOFF)
    m.w("haut_ausschnitt", (-1.8, 18.8, 2.1), (1.8, 21.05, 2.35), HAUT)
    m.w("streifen", (-4.1, 14.4, -2.3), (4.1, 15.4, 2.3), WEISS)


@kleidung("trunks", "Badehose", "Swim trunks")
def _(m):
    m.w("haut_rumpf", (-4.12, 11.8, -2.32), (4.12, 21.1, 2.32), HAUT)
    m.paar("haut_arm", (-6.1, 11.4, -1.5), (-3.95, 20.7, 1.5), HAUT)
    m.paar("haut_bein", (-3.1, 1.9, -1.6), (-0.4, 9.6, 1.6), HAUT)
    m.paar("haut_schuh", (-3.3, -0.05, -1.8), (-0.2, 2.1, 2.7), HAUT)
    m.paar("kleidung_hose_bein", (-3.6, 7.0, -1.9), (-0.2, 11.6, 1.9), STOFF)
    m.w("kleidung_bund", (-4.2, 11.2, -2.4), (4.2, 12.9, 2.4), STOFF)
    m.w("kordel", (-0.5, 10.8, 2.3), (0.5, 12.6, 2.7), WEISS)
    m.w("nabel", (-0.3, 13.9, 2.2), (0.3, 14.5, 2.42), HAUT3)


@kleidung("stripes", "Ringelshirt", "Striped shirt")
def _(m):
    for i in range(4):
        y = 12.8 + i * 2.2
        m.w(f"streifen_{i}", (-4.12, y, -2.32), (4.12, y + 1.05, 2.32), WEISS)
        m.paar(f"streifen_{i}_arm", (-6.12, y, -1.52), (-3.9, y + 1.05, 1.52), WEISS)
    m.paar("hosentraeger", (-2.6, 12.0, 2.1), (-1.8, 21.2, 2.55), TINTE)


@kleidung("robe", "Zauberrobe", "Wizard robe")
def _(m):
    rock(m, y0=0.8, stufen=3, weit=0.7)
    m.w("guertel", (-4.35, 12.0, -2.5), (4.35, 13.2, 2.5), GOLD)
    m.paar("kleidung_weit_arm", (-6.9, 10.6, -2.1), (-3.8, 15.0, 2.1), STOFF)
    m.paar("stern", (-3.0, 14.8, 2.2), (-1.8, 16.0, 2.5), GELB, dreh=(0, 0, 45))
    m.w("stern_unten", (1.2, 5.0, 3.4), (2.6, 6.4, 3.9), GELB, dreh=(0, 0, 45))
    m.w("saum", (-5.7, 0.6, -3.7), (5.7, 1.4, 3.7), GOLD)


@kleidung("vampire", "Vampirweste", "Vampire waistcoat")
def _(m):
    bluse(m, breit=1.6)
    m.paar("weste", (-4.2, 11.6, 2.0), (-1.3, 18.8, 2.55), WEINROT)
    m.w("weste_unten", (-2.0, 11.6, 2.1), (2.0, 14.2, 2.6), WEINROT)
    m.paar("kragen", (-4.6, 19.8, -3.0), (-2.4, 25.0, -0.6), TINTE, dreh=(0, 0, 22.5), um=(-3.0, 20, -1.8))
    m.w("kragen_hinten", (-3.2, 19.8, -3.6), (3.2, 24.4, -2.9), TINTE)
    m.w("amulett", (-0.7, 17.0, 2.5), (0.7, 18.4, 2.95), ROT)


@kleidung("angel", "Engelsflügel", "Angel wings")
def _(m):
    rock(m, WEISS, "gewand", y0=1.4, stufen=3, weit=0.6)
    rumpf(m, "gewand_oben", WEISS, y0=12.4)
    m.w("kleidung_kordel", (-4.4, 12.2, -2.6), (4.4, 13.0, 2.6), STOFF)
    m.paar("fluegel", (-9.0, 13.0, -3.6), (-1.0, 22.6, -2.7), WEISS, dreh=(0, 0, 22.5), um=(-1, 17, -3))
    m.paar("feder", (-11.0, 10.6, -3.5), (-6.6, 19.0, -2.8), HELL, dreh=(0, 0, 22.5), um=(-1, 17, -3))


@kleidung("devil", "Teufelsschwanz", "Devil tail")
def _(m):
    m.w("schwanz_1", (-0.5, 6.4, -4.8), (0.5, 11.4, -3.8), ROT, dreh=(22.5, 0, 0), um=(0, 11, -2.6))
    m.w("schwanz_2", (-0.5, 5.4, -8.2), (0.5, 6.4, -4.6), ROT)
    m.w("schwanz_3", (-0.5, 5.4, -8.8), (0.5, 9.0, -7.8), ROT)
    m.w("schwanz_spitze", (-1.5, 8.6, -9.0), (1.5, 10.6, -7.6), ROT, dreh=(0, 0, 45))
    bluse(m, TINTE, 1.0)
    m.paar("flamme", (-4.1, 11.9, 2.1), (-1.6, 14.0, 2.5), ORANGE)


@kleidung("toga", "Toga", "Toga")
def _(m):
    rock(m, WEISS, "toga", y0=2.4, stufen=3, weit=0.5)
    rumpf(m, "toga_oben", WEISS, y0=12.2, y1=20.0)
    m.w("schaerpe", (-1.5, 10.6, 2.3), (1.5, 23.0, 2.95), WEINROT, dreh=(0, 0, 45), um=(0, 16.4, 2.6))
    m.w("fibel", (2.6, 19.4, 2.4), (4.0, 20.8, 3.2), GOLD)
    m.w("kleidung_saum", (-5.3, 2.2, -3.4), (5.3, 3.2, 3.4), STOFF)


@kleidung("armor", "Rüstung", "Armour")
def _(m):
    rumpf(m, "brustplatte", SILBER, y0=13.0, dicke=0.45)
    m.w("grat", (-0.4, 13.4, 2.5), (0.4, 20.6, 3.0), HELL)
    m.paar("schulter_arm", (-7.0, 17.6, -2.1), (-3.8, 21.6, 2.1), GRAU)
    m.paar("schiene_arm", (-6.35, 11.4, -1.75), (-3.8, 15.4, 1.75), SILBER)
    m.w("kleidung_waffenrock", (-4.3, 7.8, -2.4), (4.3, 13.2, 2.4), STOFF)
    m.w("guertel", (-4.6, 12.4, -2.7), (4.6, 13.6, 2.7), BRAUN)
    hosenbeine(m, "schiene", GRAU, y1=8.6, d=0.35)


@kleidung("gladiator", "Gladiatorenrock", "Gladiator kit")
def _(m):
    m.paar("haut_arm", (-6.1, 11.4, -1.5), (-3.95, 20.7, 1.5), HAUT)
    m.paar("haut_bein", (-3.1, 3.6, -1.6), (-0.4, 9.6, 1.6), HAUT)
    rumpf(m, "leder", BRAUN, y0=12.4)
    for i in range(5):
        m.w(f"streifen_{i}", (-4.3 + i * 1.75, 7.4, 1.6), (-2.9 + i * 1.75, 12.6, 2.7), TWEED)
    m.w("kleidung_tunika", (-4.1, 8.0, -2.3), (4.1, 12.6, 2.1), STOFF)
    m.w("schulterplatte_arm_l", (3.8, 17.6, -2.0), (6.8, 21.6, 2.0), GOLD)
    m.w("medaille", (-1.0, 15.6, 2.4), (1.0, 17.6, 2.9), GOLD, dreh=(0, 0, 45))


@kleidung("leather", "Lederjacke", "Leather jacket")
def _(m):
    aermel(m, "leder", TINTE)
    m.w("leder_hinten", (-4.3, 11.4, -2.6), (4.3, 21.2, -1.9), TINTE)
    m.paar("leder_vorn", (-4.3, 11.4, 1.9), (-1.4, 21.2, 2.65), TINTE)
    m.paar("leder_seite", (-4.35, 11.4, -2.4), (-3.8, 21.1, 2.4), TINTE)
    m.paar("reissverschluss", (-1.6, 11.6, 2.5), (-1.25, 20.4, 2.85), SILBER)
    m.paar("kragen", (-3.4, 19.0, 2.4), (-1.5, 21.4, 3.1), STAHL, dreh=(0, 0, 22.5))
    m.paar("niete_arm", (-6.0, 20.6, -0.4), (-5.2, 21.2, 0.4), SILBER)


@kleidung("hoodie", "Kapuzenpulli", "Hoodie")
def _(m):
    m.w("kleidung_kapuze", (-3.2, 18.6, -4.4), (3.2, 22.4, -2.0), STOFF)
    m.w("kleidung_kapuze_rand", (-3.0, 20.4, -2.4), (3.0, 21.9, 2.9), STOFF)
    m.w("kleidung_beutel", (-2.8, 12.4, 2.1), (2.8, 15.4, 2.85), STOFF)
    m.paar("kordel", (-1.2, 17.2, 2.3), (-0.8, 20.6, 3.0), WEISS)
    m.w("aufdruck", (-1.5, 16.2, 2.1), (1.5, 18.4, 2.45), GELB, dreh=(0, 0, 45))


@kleidung("cardigan", "Strickjacke", "Cardigan")
def _(m):
    m.w("bluse", (-1.7, 12.2, 2.0), (1.7, 21.1, 2.4), WEISS)
    m.paar("kleidung_blende", (-2.5, 11.4, 2.1), (-1.5, 21.1, 2.75), STOFF)
    m.w("kleidung_bund", (-4.3, 10.8, -2.45), (4.3, 12.4, 2.3), STOFF)
    for i in range(3):
        m.w(f"knopf_{i}", (-2.3, 13.2 + i * 2.2, 2.6), (-1.7, 13.8 + i * 2.2, 2.95), GOLD)
    m.w("rock_1", (-4.2, 7.0, -2.4), (4.2, 11.2, 2.4), TWEED)
    m.w("rock_2", (-4.5, 4.6, -2.7), (4.5, 7.2, 2.7), TWEED)


@kleidung("sweater_vest", "Pullunder", "Sweater vest")
def _(m):
    aermel(m, "hemd", HELL)
    m.w("hemd_kragen", (-1.4, 19.8, 1.9), (1.4, 21.4, 2.6), HELL)
    for i in range(3):
        m.w(f"raute_{i}", (-3.4 + i * 2.5, 15.4, 2.1), (-1.6 + i * 2.5, 17.2, 2.45), GELB if i == 1 else WEISS, dreh=(0, 0, 45))
    m.w("bund", (-4.15, 11.8, -2.35), (4.15, 12.8, 2.35), TINTE)
    m.w("stiftetasche", (1.6, 18.0, 2.1), (3.2, 19.6, 2.5), WEISS)


@kleidung("pajama", "Schlafanzug", "Pyjamas")
def _(m):
    for i in range(4):
        m.w(f"streifen_{i}", (-3.7 + i * 2.1, 11.9, -2.32), (-3.0 + i * 2.1, 21.05, 2.32), HELL)
    m.paar("kleidung_hose_bein", (-3.3, 1.8, -1.8), (-0.3, 11.4, 1.8), STOFF)
    m.paar("streifen_bein", (-2.1, 1.9, -1.9), (-1.4, 11.3, 1.9), HELL)
    m.paar("pantoffel_schuh", (-3.5, -0.05, -1.8), (0.0, 1.9, 3.0), ROSA)


@kleidung("hero", "Heldenkostüm", "Hero suit")
def _(m):
    m.w("emblem", (-1.7, 15.2, 2.1), (1.7, 18.6, 2.6), GELB, dreh=(0, 0, 45))
    m.w("emblem_blitz", (-0.6, 15.4, 2.5), (0.6, 18.4, 2.9), ROT, dreh=(0, 0, 22.5))
    m.w("guertel", (-4.25, 11.8, -2.45), (4.25, 13.0, 2.45), GELB)
    m.w("hoeschen", (-3.75, 9.4, -2.2), (3.75, 12.0, 2.2), ROT)
    m.paar("handschuh_hand", (-6.3, 9.3, -1.5), (-3.8, 13.0, 1.5), ROT)
    m.paar("stiefel_schuh", (-3.4, -0.05, -1.9), (-0.1, 5.0, 2.7), ROT)


@kleidung("fur", "Fellgewand", "Fur pelt")
def _(m):
    m.paar("haut_arm", (-6.1, 11.4, -1.5), (-3.95, 20.7, 1.5), HAUT)
    m.paar("haut_bein", (-3.1, 1.9, -1.6), (-0.4, 9.6, 1.6), HAUT)
    m.paar("haut_schuh", (-3.3, -0.05, -1.8), (-0.2, 2.1, 2.7), HAUT)
    rumpf(m, "fell", TWEED, y0=9.4)
    m.w("fell_zacke_1", (-4.0, 7.2, -2.3), (-1.4, 9.8, 2.35), TWEED)
    m.w("fell_zacke_2", (0.6, 6.6, -2.3), (3.4, 9.8, 2.35), TWEED)
    for i, (x, y) in enumerate([(-2.6, 17), (0.8, 15), (2.4, 18.6), (-1.0, 11.4), (-3.4, 13)]):
        m.w(f"fleck_{i}", (x, y, 2.3), (x + 1.3, y + 1.2, 2.65), BRAUN)
    m.w("knochen", (-2.0, 19.8, 2.3), (2.2, 20.6, 3.0), WEISS)


@kleidung("gi", "Yoga-Kleidung", "Yoga wear")
def _(m):
    m.paar("haut_arm", (-6.1, 11.4, -1.5), (-3.95, 18.0, 1.5), HAUT)
    m.w("kleidung_bund", (-3.8, 9.8, -2.2), (3.8, 12.3, 2.2), STOFF)
    hosenbeine(m, "kleidung_leggings", STOFF, y0=3.4)
    m.paar("haut_schuh", (-3.25, -0.05, -1.75), (-0.25, 2.1, 2.65), HAUT)
    m.w("lotus_mitte", (-0.6, 15.6, 2.1), (0.6, 18.0, 2.5), ROSA)
    m.paar("lotus", (-2.2, 15.4, 2.1), (-0.6, 17.0, 2.45), ROSA, dreh=(0, 0, 45))


@kleidung("santa", "Weihnachtsmantel", "Santa coat")
def _(m):
    rumpf(m, "mantel", ROT, y0=8.4, dicke=0.8)
    aermel(m, "mantel", ROT)
    m.w("pelz_saum", (-5.0, 7.6, -3.2), (5.0, 9.2, 3.2), WEISS)
    m.w("pelz_mitte", (-0.8, 9.0, 2.9), (0.8, 21.0, 3.3), WEISS)
    m.paar("pelz_arm", (-6.5, 11.2, -1.9), (-3.7, 12.8, 1.9), WEISS)
    m.w("guertel", (-4.95, 12.4, -3.15), (4.95, 13.9, 3.15), TINTE)
    m.w("schnalle", (-1.2, 12.2, 3.1), (1.2, 14.1, 3.6), GOLD)


@kleidung("hawaii", "Hawaiihemd", "Hawaiian shirt")
def _(m):
    farben = [GELB, WEISS, ORANGE, ROSA]
    for i, (x, y) in enumerate([(-3.4, 18), (-1.8, 14.6), (1.0, 17), (2.4, 13.4), (-3.2, 12.4), (2.4, 19)]):
        m.w(f"blume_{i}", (x, y, 2.0), (x + 1.2, y + 1.2, 2.45), farben[i % 4])
    m.paar("blume_arm", (-6.15, 16.4, -0.6), (-5.7, 17.8, 0.8), GELB)
    m.w("haut_ausschnitt", (-0.9, 19.0, 2.1), (0.9, 21.1, 2.35), HAUT)
    m.w("kameragurt", (-0.35, 12.0, 2.15), (0.35, 23.0, 2.6), TINTE, dreh=(0, 0, 45), um=(0, 17, 2.4))
    m.w("kamera", (-3.6, 11.8, 2.3), (-0.8, 13.8, 3.8), TINTE)
    m.w("linse", (-2.8, 12.2, 3.7), (-1.6, 13.4, 4.4), GRAU)


@kleidung("pads", "Torwart-Ausrüstung", "Goalie pads")
def _(m):
    m.paar("kleidung_polster_arm", (-7.4, 16.8, -2.4), (-3.7, 22.0, 2.4), STOFF)
    m.w("brust", (-4.6, 14.0, -2.8), (4.6, 20.8, 2.9), WEISS)
    m.w("kleidung_streifen", (-4.7, 15.6, -2.9), (4.7, 17.4, 3.0), STOFF)
    m.paar("schoner_bein", (-3.9, 1.6, 0.6), (-0.1, 10.8, 3.2), WEISS)
    m.paar("kleidung_schoner_bein", (-4.0, 5.2, 0.8), (0.0, 6.8, 3.4), STOFF)
    m.w("fanghand_hand_l", (3.2, 8.4, -1.8), (7.2, 12.4, 2.6), BRAUN)


@kleidung("fencing", "Fechtanzug", "Fencing jacket")
def _(m):
    rumpf(m, "jacke", WEISS, y0=10.4)
    aermel(m, "jacke", WEISS)
    hosenbeine(m, "hose", WEISS, y0=5)
    m.w("kleidung_streifen", (-4.35, 16.0, -2.55), (4.35, 17.0, 2.55), STOFF)
    m.w("naht", (1.4, 10.6, 2.4), (1.8, 21.0, 2.65), SILBER)
    m.w("kleidung_handschuh_hand_r", (-6.2, 9.3, -1.4), (-3.8, 13.0, 1.4), STOFF)


@kleidung("explorer", "Expeditionsweste", "Explorer vest")
def _(m):
    m.w("weste_hinten", (-4.25, 11.6, -2.5), (4.25, 21.1, -2.0), TWEED)
    m.paar("weste_vorn", (-4.25, 11.6, 2.0), (-1.0, 21.1, 2.5), TWEED)
    m.paar("tasche", (-3.8, 16.6, 2.4), (-1.6, 18.8, 2.85), BRAUN)
    m.paar("tasche_unten", (-3.9, 12.4, 2.4), (-1.4, 15.0, 2.95), BRAUN)
    m.w("halstuch", (-2.0, 20.0, 1.8), (2.0, 21.6, 2.9), ROT)
    m.w("rucksack", (-3.4, 12.6, -5.2), (3.4, 21.6, -2.4), BRAUN)
    m.w("schlafsack", (-3.9, 21.2, -5.0), (3.9, 23.2, -3.0), HELLGRUEN)


@kleidung("pirate", "Piratenmantel", "Pirate coat")
def _(m):
    m.w("hemd", (-1.8, 12.2, 2.0), (1.8, 21.1, 2.4), WEISS)
    m.paar("kleidung_mantel_vorn", (-4.4, 5.8, 1.8), (-1.7, 21.1, 2.7), STOFF)
    m.w("kleidung_mantel_hinten", (-4.4, 5.8, -2.7), (4.4, 21.1, -1.9), STOFF)
    m.paar("borte", (-2.0, 6.0, 2.5), (-1.5, 20.8, 2.95), GOLD)
    m.paar("stulpe_arm", (-6.5, 11.3, -1.8), (-3.7, 13.4, 1.8), GOLD)
    m.w("guertel", (-4.55, 12.0, -2.8), (4.55, 13.4, 2.8), BRAUN)
    m.w("schnalle", (-1.1, 11.8, 2.7), (1.1, 13.6, 3.2), GOLD)


@kleidung("sailor", "Matrosenanzug", "Sailor suit")
def _(m):
    m.w("kragen_hinten", (-3.6, 17.0, -2.6), (3.6, 21.2, -2.1), MARINE)
    m.paar("kragen", (-3.6, 17.6, 2.1), (-0.8, 21.2, 2.55), MARINE)
    m.paar("kragen_linie", (-3.4, 18.0, 2.4), (-1.0, 18.4, 2.75), WEISS)
    m.w("knoten", (-0.9, 16.2, 2.2), (0.9, 18.4, 2.9), ROT)
    m.paar("streifen_arm", (-6.15, 12.4, -1.55), (-3.9, 13.2, 1.55), WEISS)
    hosenbeine(m, "hose", WEISS)


@kleidung("jester", "Narrenkleid", "Motley")
def _(m):
    m.w("feld_1", (0, 16.4, 2.0), (4.15, 21.1, 2.45), GELB)
    m.w("feld_2", (-4.15, 11.8, 2.0), (0, 16.4, 2.45), GELB)
    m.w("feld_bein_r", (-3.2, 1.9, -1.7), (-0.3, 11.2, 1.7), GELB)
    m.w("kleidung_feld_bein_l", (0.3, 1.9, -1.7), (3.2, 11.2, 1.7), STOFF)
    for i in range(5):
        m.w(f"kragen_{i}", (-4.4 + i * 1.8, 18.8 - (i % 2) * 0.8, 1.6), (-2.8 + i * 1.8, 21.6, 2.9), ROT if i % 2 else VIOLETT)
        m.w(f"schelle_{i}", (-3.95 + i * 1.8, 18.0 - (i % 2) * 0.8, 2.1), (-3.25 + i * 1.8, 18.9 - (i % 2) * 0.8, 2.9), GOLD)


@kleidung("straw", "Strohfüllung", "Straw stuffing")
def _(m):
    m.paar("stroh_arm", (-6.4, 9.0, -1.7), (-3.7, 11.8, 1.7), GELB)
    m.w("stroh_hals", (-2.4, 20.6, -2.0), (2.4, 21.8, 2.6), GELB)
    m.w("flicken_1", (-3.0, 13.4, 2.1), (-0.6, 15.8, 2.5), TWEED)
    m.w("flicken_2", (1.0, 16.6, 2.1), (3.0, 18.6, 2.5), ROT)
    m.paar("stroh_bein", (-3.4, 1.4, -1.8), (-0.2, 3.4, 1.8), GELB)
    m.w("strick", (-4.2, 12.0, -2.4), (4.2, 12.7, 2.4), BRAUN)


@kleidung("cheer", "Cheerleader-Kleid", "Cheer uniform")
def _(m):
    rock(m, y0=8.2, stufen=2, weit=0.9)
    for i in range(4):
        m.w(f"falte_{i}", (-4.4 + i * 2.5, 8.3, 2.9), (-3.4 + i * 2.5, 10.6, 3.35), WEISS)
    m.paar("haut_bein", (-3.1, 3.4, -1.6), (-0.4, 9.0, 1.6), HAUT)
    m.paar("winkel", (-3.4, 16.4, 2.1), (-0.1, 17.8, 2.5), WEISS, dreh=(0, 0, 22.5))
    m.paar("haut_arm", (-6.1, 11.4, -1.5), (-3.95, 17.4, 1.5), HAUT)
    m.paar("socke_bein", (-3.15, 1.9, -1.65), (-0.35, 3.8, 1.65), WEISS)


@kleidung("roman", "Pharaonengewand", "Pharaoh robe")
def _(m):
    rock(m, WEISS, "gewand", y0=2.6, stufen=3, weit=0.4)
    m.w("kragen_1", (-4.4, 18.6, -2.6), (4.4, 21.2, 2.7), GOLD)
    m.w("kragen_2", (-3.8, 17.4, 2.0), (3.8, 18.8, 2.8), BLAU)
    m.w("guertel", (-4.4, 12.0, -2.6), (4.4, 13.2, 2.6), GOLD)
    m.w("schurz", (-1.2, 5.0, 2.8), (1.2, 12.4, 3.5), BLAU)
    m.paar("reif_arm", (-6.25, 13.6, -1.65), (-3.8, 14.8, 1.65), GOLD)


@kleidung("vest", "Weste", "Waistcoat")
def _(m):
    aermel(m, "hemd", WEISS)
    bluse(m)
    m.w("kette", (0.6, 14.6, 2.3), (3.2, 15.0, 2.8), GOLD)
    for i in range(3):
        m.w(f"knopf_{i}", (-0.3, 13.0 + i * 1.6, 2.4), (0.3, 13.6 + i * 1.6, 2.8), GOLD)
    m.w("kleidung_unten", (-1.4, 12.0, 2.1), (1.4, 16.8, 2.55), STOFF)
    kragen(m, HELL)


@kleidung("tattoo", "Tätowierte Arme", "Tattooed arms")
def _(m):
    m.paar("haut_arm", (-6.15, 11.4, -1.55), (-3.9, 18.4, 1.55), HAUT)
    m.w("stempel_a_arm_r", (-6.3, 13.4, -0.8), (-6.1, 16.2, 1.0), LILA)
    m.w("stempel_b_arm_r", (-5.8, 13.6, 1.5), (-4.3, 16.0, 1.75), LILA)
    m.w("herz_arm_l", (4.4, 14.0, 1.5), (5.7, 15.4, 1.75), ROT, dreh=(0, 0, 45))
    m.w("bluse", (-1.5, 12.2, 2.0), (1.5, 21.1, 2.4), WEISS)
    m.w("rock_1", (-4.2, 5.4, -2.5), (4.2, 11.6, 2.5), TWEED)


@kleidung("bathrobe", "Bademantel", "Bathrobe")
def _(m):
    rock(m, y0=5.6, stufen=2, weit=0.4)
    m.paar("kleidung_schal", (-2.7, 13.0, 2.1), (-0.8, 21.3, 2.9), STOFF)
    m.w("haut_ausschnitt", (-0.9, 15.6, 2.0), (0.9, 21.1, 2.4), HAUT)
    m.w("guertel", (-4.4, 12.0, -2.6), (4.4, 13.2, 2.65), WEISS)
    m.w("knoten", (0.4, 9.4, 2.7), (1.6, 13.4, 3.3), WEISS)


# ---------- Accessoires (Ursprung = Griffpunkt der rechten Hand oder Körperraum) ----------

def accessoire(id_: str, de: str, en: str, slot: str = "hand_socket"):
    return modell("accessory", id_, de, en, slot)


@accessoire("boxing_gloves", "Boxhandschuhe", "Boxing gloves", "body")
def _(m):
    m.paar("handschuh_hand", (-7.0, 7.6, -2.0), (-3.4, 11.8, 2.4), ROT)
    m.paar("daumen_hand", (-4.2, 9.0, 1.6), (-3.0, 11.2, 3.2), ROT)
    m.paar("buendchen_hand", (-6.5, 11.6, -1.7), (-3.6, 13.2, 1.7), WEISS)


@accessoire("pompoms", "Pompons", "Pom-poms", "body")
def _(m):
    m.paar("pompon_hand", (-7.6, 7.4, -2.4), (-2.8, 11.6, 2.6), PINK)
    m.paar("pompon_oben_hand", (-6.8, 6.4, -1.6), (-3.6, 12.6, 1.8), WEISS)
    m.paar("pompon_mitte_hand", (-8.2, 8.4, -1.4), (-2.2, 10.6, 1.8), PINK)


@accessoire("beer_mug", "Bierkrug", "Beer mug")
def _(m):
    m.w("krug", (-1.6, -1.4, -0.2), (1.6, 3.0, 3.0), GOLD)
    m.w("schaum", (-1.9, 2.8, -0.5), (1.9, 4.4, 3.3), WEISS)
    m.w("schaum_tropfen", (0.6, 1.4, 2.8), (1.6, 3.0, 3.4), WEISS)
    m.w("henkel", (-2.8, -0.6, 0.9), (-1.6, 2.4, 1.9), SILBER)


@accessoire("shot_tray", "Tablett mit einem Glas", "Tray with one glass")
def _(m):
    m.w("tablett", (-4.6, 0.4, -1.2), (3.0, 1.0, 5.6), SILBER)
    m.w("rand", (-4.8, 0.9, -1.4), (3.2, 1.4, -0.9), GRAU)
    m.w("glas", (-1.6, 1.0, 1.8), (0.0, 3.4, 3.4), CYAN)
    m.w("muenze_1", (-3.8, 1.0, 3.2), (-2.6, 1.5, 4.4), GOLD)
    m.w("muenze_2", (1.0, 1.0, 0.4), (2.2, 1.8, 1.6), GOLD)


@accessoire("ladder", "Leiter", "Ladder")
def _(m):
    m.w("holm_a", (-1.0, -9.2, -2.6), (0.0, 18.0, -1.8), GOLD)
    m.w("holm_b", (-1.0, -9.2, 2.0), (0.0, 18.0, 2.8), GOLD)
    for i in range(7):
        m.w(f"sprosse_{i}", (-0.8, -7.0 + i * 3.6, -2.0), (-0.2, -6.2 + i * 3.6, 2.2), TWEED)


@accessoire("foil", "Florett", "Foil")
def _(m):
    m.w("griff", (-0.4, -1.6, -0.4), (0.4, 1.2, 0.4), TINTE)
    m.w("glocke", (-1.3, 1.0, -1.3), (1.3, 1.6, 1.3), GOLD)
    m.w("klinge", (-0.25, 1.5, -0.25), (0.25, 15.0, 0.25), HELL)
    m.w("knopf", (-0.45, 14.8, -0.45), (0.45, 15.7, 0.45), ROT)


@accessoire("cauldron", "Hexenkessel", "Cauldron")
def _(m):
    m.w("kessel", (-3.4, -7.6, -1.6), (2.2, -3.0, 4.0), TINTE)
    m.w("kessel_rand", (-3.8, -3.2, -2.0), (2.6, -2.2, 4.4), STAHL)
    m.w("trank", (-3.0, -2.6, -1.2), (1.8, -2.0, 3.6), HELLGRUEN)
    m.w("blase", (-1.6, -2.2, 0.8), (-0.4, -1.0, 2.0), HELLGRUEN)
    m.w("henkel", (-0.9, -2.4, 0.9), (-0.3, 0.6, 1.5), STAHL)


@accessoire("jetpack", "Jetpack", "Jetpack", "body")
def _(m):
    m.paar("tank", (-3.4, 11.6, -5.6), (-0.4, 20.8, -2.4), SILBER)
    m.paar("kuppe", (-2.9, 20.6, -5.1), (-0.9, 22.0, -2.9), ROT)
    m.paar("duese", (-2.8, 10.0, -5.0), (-1.0, 11.8, -3.0), STAHL)
    m.paar("flamme", (-2.5, 7.0, -4.7), (-1.3, 10.2, -3.3), ORANGE)
    m.paar("gurt", (-2.8, 12.0, 2.1), (-1.8, 21.3, 2.6), TINTE)


@accessoire("torch", "Fackel", "Torch")
def _(m):
    m.w("stock", (-0.6, -3.0, -0.6), (0.6, 6.4, 0.6), BRAUN)
    m.w("wickel", (-1.0, 5.6, -1.0), (1.0, 7.8, 1.0), TWEED)
    m.w("flamme_1", (-1.4, 7.4, -1.4), (1.4, 10.0, 1.4), ORANGE)
    m.w("flamme_2", (-0.8, 9.6, -0.8), (0.8, 12.0, 0.8), GELB)


@accessoire("crystal_ball", "Kristallkugel", "Crystal ball")
def _(m):
    m.w("sockel", (-1.8, -0.4, -0.2), (1.8, 0.8, 3.4), GOLD)
    m.w("kugel", (-2.2, 0.8, -0.6), (2.2, 5.2, 3.8), VIOLETT)
    m.w("kugel_breit", (-2.7, 1.6, 0.0), (2.7, 4.4, 3.2), VIOLETT)
    m.w("glanz", (-1.4, 3.4, 3.6), (-0.2, 4.6, 4.0), WEISS)


@accessoire("laptop", "Rechner unterm Arm", "Laptop")
def _(m):
    m.w("geraet", (-0.6, -1.6, -3.2), (0.6, 4.6, 4.2), SILBER)
    m.w("deckel", (-1.1, -1.6, -3.2), (-0.6, 4.6, 4.2), STAHL)
    m.w("aufkleber", (-1.35, 0.8, -0.6), (-1.05, 2.8, 1.4), HELLGRUEN)


@accessoire("plunger", "Saugglocke", "Plunger")
def _(m):
    m.w("stiel", (-0.5, -2.4, -0.5), (0.5, 9.0, 0.5), GOLD)
    m.w("glocke_1", (-1.6, 8.6, -1.6), (1.6, 10.2, 1.6), ROT)
    m.w("glocke_2", (-2.3, 10.0, -2.3), (2.3, 11.8, 2.3), ROT)


@accessoire("scissors", "Schere und Kamm", "Scissors and comb")
def _(m):
    m.paar("griff", (-1.9, -1.4, -0.3), (-0.3, 0.4, 0.4), ROT)
    m.w("klinge_1", (-0.6, 0.2, -0.3), (0.2, 6.4, 0.1), HELL, dreh=(0, 0, 11.25), um=(0, 0.5, 0))
    m.w("klinge_2", (-0.2, 0.2, 0.1), (0.6, 6.4, 0.5), SILBER, dreh=(0, 0, -11.25), um=(0, 0.5, 0))


@accessoire("trophy", "Pokal", "Trophy")
def _(m):
    m.w("fuss", (-1.5, -1.6, 0.0), (1.5, -0.6, 3.0), TINTE)
    m.w("schaft", (-0.5, -0.6, 1.0), (0.5, 1.4, 2.0), GOLD)
    m.w("becher", (-2.0, 1.2, -0.5), (2.0, 5.4, 3.5), GELB)
    m.paar("henkel", (-3.1, 2.2, 1.0), (-2.0, 4.8, 2.0), GOLD)


@accessoire("teddy", "Teddybär", "Teddy bear")
def _(m):
    m.w("bauch", (-1.7, -1.6, -0.4), (1.7, 2.0, 2.4), TWEED)
    m.w("kopf", (-1.6, 1.8, -0.4), (1.6, 4.6, 2.4), TWEED)
    m.paar("ohr", (-2.1, 4.0, 0.4), (-0.9, 5.2, 1.4), BRAUN)
    m.w("schnauze", (-0.7, 2.2, 2.3), (0.7, 3.2, 3.0), HELL)
    m.paar("auge", (-1.1, 3.3, 2.3), (-0.6, 3.8, 2.6), SCHWARZ)
    m.paar("bein", (-1.9, -2.8, 0.2), (-0.5, -1.4, 2.8), BRAUN)


@accessoire("invisible_box", "Unsichtbare Kiste", "Invisible box", "body")
def _(m):
    d = 0.35
    for i, (x, z) in enumerate([(-8.5, -4.5), (8.5, -4.5), (-8.5, 6), (8.5, 6)]):
        m.w(f"kante_hoch_{i}", (x - d, 0, z - d), (x + d, 29, z + d), CYAN)
    for i, y in enumerate((0.2, 29)):
        m.w(f"kante_vorn_{i}", (-8.5, y - d / 2, 6 - d), (8.5, y + d, 6 + d), CYAN)
        m.w(f"kante_hinten_{i}", (-8.5, y - d / 2, -4.5 - d), (8.5, y + d, -4.5 + d), CYAN)
        m.paar(f"kante_seite_{i}", (-8.5 - d, y - d / 2, -4.5), (-8.5 + d, y + d, 6), CYAN)


# ---------- Eigene Körper ----------

def koerper(id_: str, de: str, en: str):
    return modell("body", id_, de, en, "root")


def grund(m: Modell) -> None:
    m.gruppe("koerper")


def beine(m, farbe, schuhe, y1=11.0, innen=0.5, breit=2.5, tief=1.5, fuss=2.6):
    m.paar("bein", (-innen - breit, 1.8, -tief), (-innen, y1, tief), farbe, "koerper")
    m.paar("schuh", (-innen - breit - 0.2, 0, -tief - 0.2), (-innen + 0.2, 2, fuss), schuhe, "koerper")


def arme(m, farbe, hand, x=4.0, y1=20.5, breit=2.0, lang=9.0, name="arm", z=0.0):
    m.paar(name, (-x - breit, y1 - lang, z - 1.3), (-x, y1, z + 1.3), farbe, "koerper")
    m.paar("hand", (-x - breit + 0.1, y1 - lang - 2, z - 1.1), (-x - 0.1, y1 - lang, z + 1.1), hand, "koerper")
    m.gruppe("hand_socket", (-x - breit / 2, y1 - lang - 2, z + 0.5), "koerper")


def kopf(m, y, oben, augen_y, vorn, mund_y, mund_b=2.2, augen_x=1.6, lippe=None, auge=SCHWARZ, augengroesse=0.6, mund=SCHWARZ):
    """Kopfgruppe mit Augen, Mund, Kiefer und allen Sockets. `vorn` = z der Gesichtsfläche, `oben` = Scheitel."""
    m.gruppe("head", (0, y, 0))
    m.gruppe("jaw_pivot", (0, mund_y, vorn - 4), "head")
    m.gruppe("hat_socket", (0, oben, 0), "head")
    m.gruppe("glasses_socket", (0, augen_y, vorn + 0.2), "head")
    g = augengroesse
    m.paar("auge", (-augen_x - g, augen_y - g, vorn - 0.05), (-augen_x + g, augen_y + g, vorn + 0.2), auge, "head")
    m.w("mundraum", (-mund_b, mund_y - 0.9, vorn - 0.3), (mund_b, mund_y + 0.35, vorn + 0.12), mund, "head")
    if lippe:
        m.w("kiefer", (-mund_b - 0.3, mund_y - 1.6, vorn - 0.4), (mund_b + 0.3, mund_y - 0.35, vorn + 0.35), lippe, "jaw_pivot")
    else:
        m.w("kiefer", (-mund_b, mund_y - 1.0, vorn - 0.2), (mund_b, mund_y - 0.45, vorn + 0.18), ROT, "jaw_pivot")


def glanzaugen(m, augen_y, vorn, augen_x=1.6):
    m.paar("augenglanz", (-augen_x - 0.1, augen_y + 0.05, vorn + 0.15), (-augen_x + 0.4, augen_y + 0.5, vorn + 0.3), WEISS, "head")


def mensch(m, hose=SCHIEFER, schuhe=TINTE, arm="kleidung", hand=HAUT, rumpffarbe=None):
    """Rumpf, Arme und Beine wie der Gast-Grundkörper, für Rollen mit eigenem Kopf."""
    grund(m)
    beine(m, hose, schuhe)
    m.w("huefte", (-3.5, 10, -2), (3.5, 12, 2), hose, "koerper")
    m.w("rumpf" if rumpffarbe else "kleidung_rumpf", (-4, 12, -2.2), (4, 21, 2.2), rumpffarbe or STOFF, "koerper")
    arme(m, STOFF if arm == "kleidung" else arm, hand, name="kleidung_arm" if arm == "kleidung" else "arm")


@koerper("fried_egg", "Spiegelei", "Fried egg")
def _(m):
    grund(m)
    beine(m, WEISS, TINTE, y1=8.6, innen=0.8, breit=1.6, tief=0.9)
    arme(m, WEISS, HELL, x=7.4, y1=17.5, breit=1.5, lang=6)
    m.w("kleidung_hose", (-3.6, 7.2, -1.3), (3.6, 9.6, 1.4), STOFF, "koerper")
    kopf(m, 9, 24.4, 18.0, 3.0, 14.6)
    for i, (a, b) in enumerate([((-6.6, 9.4, -1.0), (6.4, 22.6, 0.9)), ((-8.2, 11.6, -0.9), (-5.8, 19.4, 0.8)), ((5.8, 12.6, -0.9), (8.0, 20.8, 0.8)),
                                ((-4.4, 22.0, -0.9), (2.4, 24.4, 0.8)), ((1.0, 8.6, -0.85), (5.2, 10.0, 0.75))]):
        m.w(f"eiweiss_{i}", a, b, WEISS, "head")
    m.w("rand", (-7.2, 9.0, -1.2), (6.9, 23.0, -0.6), TWEED, "head")
    m.w("dotter", (-4.0, 12.4, 0.8), (4.0, 20.4, 2.3), GELB, "head")
    m.w("dotter_mitte", (-3.4, 13.0, 2.2), (3.4, 19.8, 3.0), GELB, "head")
    m.w("glanz", (1.4, 18.6, 2.9), (2.8, 19.5, 3.2), WEISS, "head")


@koerper("gummy_bear", "Gummibärchen", "Gummy bear")
def _(m):
    grund(m)
    m.paar("bein", (-4.2, 1.6, -2.2), (-0.4, 6.6, 2.4), ROT, "koerper")
    m.paar("schuh", (-4.4, 0, -2.2), (-0.3, 2.2, 3.6), ROT, "koerper")
    m.w("rumpf", (-4.6, 5.6, -2.8), (4.6, 16.0, 2.8), ROT, "koerper")
    m.w("bauch", (-3.0, 6.8, 2.7), (3.0, 13.6, 3.6), PINK, "koerper")
    m.w("kleidung_fliege", (-2.2, 14.6, 2.6), (2.2, 16.4, 3.8), STOFF, "koerper")
    arme(m, ROT, ROT, x=4.4, y1=15.4, breit=2.4, lang=5)
    kopf(m, 16, 25.0, 21.4, 3.6, 18.6, lippe=PINK)
    m.w("kopf", (-4.4, 16.0, -3.2), (4.4, 25.0, 3.4), ROT, "head")
    m.paar("ohr", (-5.2, 23.4, -1.4), (-2.4, 26.6, 1.2), ROT, "head")
    m.paar("ohr_innen", (-4.6, 24.0, 1.1), (-3.0, 25.8, 1.5), PINK, "head")
    m.w("schnauze", (-1.6, 19.2, 3.3), (1.6, 20.8, 4.4), PINK, "head")
    m.w("nase", (-0.7, 20.3, 4.2), (0.7, 21.2, 4.8), SCHWARZ, "head")
    glanzaugen(m, 21.4, 3.6)


@koerper("teabag", "Teebeutel", "Teabag")
def _(m):
    grund(m)
    beine(m, TWEED, TINTE, y1=7.4, innen=0.8, breit=1.5, tief=0.9)
    arme(m, HELL, WEISS, x=5.2, y1=15.6, breit=1.4, lang=5.6)
    kopf(m, 7, 23.8, 18.4, 2.4, 15.2)
    m.w("beutel_unten", (-5.6, 6.6, -2.2), (5.6, 13.0, 2.2), TWEED, "head")
    m.w("tee_rand", (-5.0, 12.8, -2.1), (5.0, 13.8, 2.25), HAUT2, "head")
    m.w("beutel_mitte", (-5.2, 13.6, -2.0), (5.2, 20.4, 2.3), HELL, "head")
    m.w("beutel_oben", (-4.0, 20.2, -1.5), (4.0, 22.4, 1.6), HELL, "head")
    m.w("falz", (-3.0, 22.2, -1.0), (3.0, 23.8, 1.0), WEISS, "head")
    m.w("klammer", (-0.9, 22.8, 0.8), (0.9, 23.5, 1.4), GRAU, "head")
    m.w("faden_1", (-0.2, 23.6, -0.2), (0.2, 26.0, 0.2), WEISS, "head")
    m.w("faden_2", (0.0, 25.6, -0.2), (7.4, 26.0, 0.2), WEISS, "head")
    m.w("faden_3", (7.0, 20.4, -0.2), (7.4, 26.0, 0.2), WEISS, "head")
    m.w("kleidung_etikett", (5.6, 16.4, -0.4), (8.8, 20.6, 0.4), STOFF, "head")
    m.w("tropfen", (-3.6, 5.2, 0.8), (-2.8, 6.8, 1.6), HAUT3, "koerper")


@koerper("pumpkin", "Kürbis", "Pumpkin")
def _(m):
    mensch(m, hand=WEISS)
    m.w("schal", (-3.2, 20.2, -2.6), (3.2, 21.8, 3.0), TINTE, "koerper")
    kopf(m, 21, 30.2, 27.0, 5.0, 23.6, mund_b=3.0, augen_x=2.4, augengroesse=1.0, lippe=ORANGE)
    m.w("kuerbis", (-5.6, 21.2, -4.6), (5.6, 30.0, 4.6), ORANGE, "head")
    for i, x in enumerate((-4.4, -0.9, 2.6)):
        m.w(f"rippe_{i}", (x, 21.0, -5.0), (x + 1.8, 30.3, 5.0), ORANGE, "head")
    for i, x in enumerate((-2.5, 1.0)):
        m.w(f"rille_{i}", (x, 21.5, -4.75), (x + 1.4, 29.8, 4.75), HAUT3, "head")
    m.paar("kuerbis_seite", (-6.4, 22.4, -3.4), (-5.4, 28.8, 3.4), ORANGE, "head")
    m.w("zahn_1", (-1.8, 23.2, 4.9), (-0.8, 24.0, 5.3), ORANGE, "head")
    m.w("zahn_2", (0.9, 23.2, 4.9), (1.9, 24.0, 5.3), ORANGE, "head")
    m.w("nase", (-0.6, 24.9, 4.9), (0.6, 25.9, 5.25), SCHWARZ, "head")
    m.w("stiel", (-1.0, 30.0, -1.0), (1.0, 32.4, 1.0), GRUEN, "head", dreh=(0, 0, 22.5))
    m.w("blatt", (0.8, 30.0, -1.2), (4.2, 30.6, 1.8), HELLGRUEN, "head")


@koerper("broccoli", "Brokkoli", "Broccoli")
def _(m):
    grund(m)
    beine(m, HELLGRUEN, BRAUN, y1=8.4, innen=0.4, breit=2.0, tief=1.2)
    arme(m, HELLGRUEN, HELLGRUEN, x=3.6, y1=14.6, breit=1.8, lang=5.4)
    m.w("kleidung_hose", (-3.4, 7.4, -2.4), (3.4, 10.2, 2.5), STOFF, "koerper")
    kopf(m, 9, 26.4, 16.6, 2.8, 13.6)
    m.w("strunk", (-3.6, 9.6, -2.6), (3.6, 19.6, 2.6), HELLGRUEN, "head")
    for i, (x, y, z, b) in enumerate([(-4.6, 18.6, -0.6, 3.0), (4.6, 18.6, -0.6, 3.0), (0, 19.2, 2.0, 3.2), (0, 19.0, -3.0, 3.4), (-3.0, 21.8, 0.4, 3.0),
                                      (3.0, 21.8, 0.4, 3.0), (0, 22.6, -0.6, 3.4)]):
        m.w(f"roeschen_{i}", (x - b, y, z - b * 0.9), (x + b, y + 4.2, z + b * 0.9), GRUEN, "head")
    m.w("vogelnest", (1.4, 26.0, -0.8), (4.6, 27.0, 2.0), TWEED, "head")
    m.w("vogel", (2.2, 26.6, 0.0), (3.8, 28.2, 1.6), GELB, "head")
    m.w("vogel_schnabel", (2.7, 27.1, 1.5), (3.3, 27.6, 2.2), ORANGE, "head")
    glanzaugen(m, 16.6, 2.8)


@koerper("sushi", "Sushi-Röllchen", "Sushi roll")
def _(m):
    grund(m)
    beine(m, TINTE, WEISS, y1=8, innen=0.8, breit=1.6, tief=1.0)
    arme(m, TINTE, WEISS, x=6.4, y1=17, breit=1.5, lang=6)
    kopf(m, 8, 23.6, 19.6, 3.8, 11.6, augen_x=2.6)
    m.w("nori_a", (-6.8, 10.0, -3.0), (6.8, 21.2, 3.0), TINTE, "head")
    m.w("nori_b", (-5.0, 7.8, -3.0), (5.0, 23.4, 3.0), TINTE, "head")
    m.w("reis_a", (-5.8, 10.8, 2.9), (5.8, 20.4, 3.6), WEISS, "head")
    m.w("reis_b", (-4.2, 8.8, 2.9), (4.2, 22.4, 3.6), WEISS, "head")
    m.w("lachs", (-1.9, 13.6, 3.5), (1.9, 17.4, 4.6), ORANGE, "head")
    m.w("gurke", (0.6, 13.2, 3.5), (2.6, 15.0, 4.8), HELLGRUEN, "head")
    for i, (x, y) in enumerate([(-5.0, 13), (4.2, 18.4), (-3.4, 21.0), (3.0, 9.6), (-4.6, 17.6)]):
        m.w(f"korn_{i}", (x, y, 3.55), (x + 0.9, y + 0.5, 3.85), HELL, "head")
    m.w("kleidung_band", (-6.95, 20.6, -1.4), (6.95, 21.8, 1.4), STOFF, "head")


@koerper("toast", "Toast", "Toast")
def _(m):
    grund(m)
    beine(m, TWEED, TINTE, y1=8.6, innen=0.9, breit=1.6, tief=0.9)
    arme(m, TWEED, HAUT2, x=6.4, y1=17, breit=1.5, lang=6)
    m.w("kleidung_hose", (-5.0, 7.0, -1.7), (5.0, 9.6, 1.9), STOFF, "koerper")
    kopf(m, 9, 25.4, 18.4, 2.2, 14.8)
    m.w("kruste", (-6.4, 9.0, -1.5), (6.4, 20.4, 1.5), TWEED, "head")
    m.w("kruste_oben", (-7.0, 20.0, -1.5), (7.0, 24.4, 1.5), TWEED, "head")
    m.w("kruste_kuppe", (-5.8, 24.2, -1.5), (5.8, 25.4, 1.5), TWEED, "head")
    m.w("brot", (-5.4, 9.9, 1.4), (5.4, 20.6, 2.1), HAUT, "head")
    m.w("brot_oben", (-6.0, 20.2, 1.4), (6.0, 24.2, 2.1), HAUT, "head")
    m.w("butter", (0.8, 20.2, 2.0), (4.4, 23.2, 2.9), GELB, "head", dreh=(0, 0, 22.5))
    m.w("butter_lauf", (1.8, 17.4, 2.0), (2.8, 20.6, 2.5), GELB, "head")
    glanzaugen(m, 18.4, 2.2)


@koerper("pudding", "Wackelpudding", "Jelly")
def _(m):
    grund(m)
    beine(m, WEISS, TINTE, y1=6.6, innen=1.0, breit=1.6, tief=0.9)
    arme(m, HELLGRUEN, WEISS, x=5.8, y1=14, breit=1.4, lang=4.8)
    m.w("teller", (-8.0, 6.0, -5.2), (8.0, 7.0, 5.2), HELL, "koerper")
    m.w("kleidung_tellerrand", (-8.4, 6.6, -5.6), (8.4, 7.3, 5.6), STOFF, "koerper")
    kopf(m, 7, 23.4, 15.6, 4.3, 12.4)
    m.w("pudding_1", (-6.2, 7.2, -4.4), (6.2, 13.4, 4.2), HELLGRUEN, "head")
    m.w("pudding_2", (-5.2, 13.2, -3.8), (5.2, 17.8, 4.0), HELLGRUEN, "head")
    m.w("pudding_3", (-4.0, 17.6, -3.0), (4.0, 20.0, 3.0), HELLGRUEN, "head")
    m.w("sahne_1", (-3.2, 19.8, -2.6), (3.2, 21.4, 2.6), WEISS, "head")
    m.w("sahne_2", (-1.8, 21.2, -1.6), (1.8, 22.6, 1.6), WEISS, "head")
    m.w("kirsche", (-1.0, 22.4, -1.0), (1.0, 24.2, 1.0), ROT, "head")
    m.w("kirschstiel", (-0.2, 24.0, -0.2), (0.2, 25.8, 0.2), GRUEN, "head", dreh=(0, 0, 22.5))
    m.paar("schweiss", (-5.6, 15.6, 3.9), (-4.9, 17.0, 4.4), CYAN, "head")
    m.paar("braue", (-2.7, 17.0, 3.9), (-0.8, 17.5, 4.4), GRUEN, "head", dreh=(0, 0, 22.5))


@koerper("lemon", "Zitrone", "Lemon")
def _(m):
    grund(m)
    beine(m, GELB, TINTE, y1=7.4, innen=0.7, breit=1.6, tief=1.0)
    arme(m, GELB, WEISS, x=5.6, y1=16.4, breit=1.5, lang=5.8)
    m.w("kleidung_hose", (-3.8, 6.8, -2.9), (3.8, 9.4, 3.0), STOFF, "koerper")
    kopf(m, 8, 25.4, 18.2, 4.7, 14.4)
    m.w("zitrone_mitte", (-6.0, 10.6, -4.4), (6.0, 21.4, 4.4), GELB, "head")
    m.w("zitrone_unten", (-4.4, 8.4, -3.4), (4.4, 10.8, 3.6), GELB, "head")
    m.w("zitrone_oben", (-4.4, 21.2, -3.4), (4.4, 23.6, 3.4), GELB, "head")
    m.w("zipfel", (-1.8, 23.4, -1.6), (1.8, 25.4, 1.6), GELB, "head")
    m.w("blatt", (0.6, 25.0, -1.0), (4.8, 25.7, 1.4), HELLGRUEN, "head", dreh=(0, 0, 22.5))
    m.w("vorn", (-4.6, 12.0, 4.2), (4.6, 20.4, 4.7), GELB, "head")
    m.paar("braue", (-3.2, 19.2, 4.5), (-0.5, 20.0, 5.1), BRAUN, "head", dreh=(0, 0, -22.5))
    m.paar("pore", (-5.0, 13.2, 4.3), (-4.3, 13.9, 4.6), GOLD, "head")
    m.paar("wange", (-4.2, 15.0, 4.6), (-2.8, 16.0, 4.85), ORANGE, "head")


@koerper("onion", "Zwiebel", "Onion")
def _(m):
    grund(m)
    beine(m, HAUT, TINTE, y1=7.4, innen=0.7, breit=1.6, tief=1.0)
    arme(m, LILA, HAUT, x=5.8, y1=15.4, breit=1.5, lang=5.4)
    m.w("kleidung_hose", (-3.8, 6.6, -3.0), (3.8, 9.0, 3.1), STOFF, "koerper")
    kopf(m, 8, 23.6, 16.8, 4.9, 13.2)
    m.w("zwiebel_mitte", (-6.2, 9.8, -4.8), (6.2, 18.2, 4.8), LILA, "head")
    m.w("zwiebel_unten", (-4.6, 8.0, -3.6), (4.6, 10.0, 3.6), LILA, "head")
    m.w("zwiebel_oben", (-4.6, 18.0, -3.6), (4.6, 20.6, 3.6), LILA, "head")
    m.w("zwiebel_hals", (-2.4, 20.4, -2.0), (2.4, 23.0, 2.0), HAUT2, "head")
    for i, x in enumerate((-4.6, 3.6)):
        m.w(f"linie_{i}", (x, 9.0, 4.7), (x + 0.9, 19.0, 5.0), ROSA, "head")
    for i, (x, d) in enumerate([(-1.2, 22.5), (0, 0), (1.2, -22.5)]):
        m.w(f"trieb_{i}", (x - 0.5, 22.6, -0.5), (x + 0.5, 28.2, 0.5), HELLGRUEN, "head", dreh=(0, 0, d), um=(x, 22.8, 0))
    m.paar("traene", (-2.0, 14.2, 4.85), (-1.2, 15.8, 5.2), CYAN, "head")


@koerper("pizza_slice", "Pizzastück", "Pizza slice")
def _(m):
    grund(m)
    beine(m, TWEED, ROT, y1=7.0, innen=0.4, breit=1.4, tief=0.8)
    arme(m, TWEED, WEISS, x=4.8, y1=18, breit=1.4, lang=6)
    kopf(m, 7, 27.0, 20.2, 2.0, 16.6)
    for i, (b, y) in enumerate([(1.6, 6.0), (2.8, 8.6), (4.0, 11.2), (5.2, 13.8), (6.4, 16.4), (7.6, 19.0)]):
        m.w(f"teig_{i}", (-b, y, -1.0), (b, y + 2.8, 0.8), TWEED, "head")
        m.w(f"kaese_{i}", (-b + 0.5, y + 0.1, 0.7), (b - 0.5, y + 2.7, 1.6), GELB, "head")
    m.w("rand", (-8.6, 21.6, -1.6), (8.6, 24.6, 2.2), TWEED, "head")
    m.w("rand_oben", (-7.6, 24.4, -1.2), (7.6, 25.6, 1.8), HAUT2, "head")
    for i, (x, y) in enumerate([(-5.8, 18.6), (4.0, 17.6), (-1.2, 11.0), (-3.4, 14.0)]):
        m.w(f"salami_{i}", (x, y, 1.5), (x + 2.2, y + 2.2, 2.0), ROT, "head")
    m.w("basilikum", (1.6, 12.4, 1.5), (3.4, 13.6, 2.0), GRUEN, "head")
    m.w("kaesefaden", (-2.6, 5.0, 0.8), (-1.8, 9.0, 1.5), GELB, "head")
    m.w("kleidung_serviette", (-2.4, 24.6, -1.4), (2.4, 27.0, 1.8), STOFF, "head")


@koerper("lollipop", "Lolli", "Lollipop")
def _(m):
    grund(m)
    beine(m, WEISS, ROT, y1=8, innen=0.3, breit=1.4, tief=0.8)
    arme(m, WEISS, WEISS, x=1.6, y1=13.6, breit=1.4, lang=4.8)
    m.w("stiel", (-1.4, 7.4, -1.1), (1.4, 15.0, 1.1), WEISS, "koerper")
    m.w("kleidung_schleife", (-3.4, 13.2, 0.6), (3.4, 15.4, 2.0), STOFF, "koerper")
    kopf(m, 15, 28.6, 22.4, 2.4, 19.0)
    m.w("lolli_a", (-6.6, 17.0, -1.8), (6.6, 26.4, 1.8), PINK, "head")
    m.w("lolli_b", (-4.8, 15.0, -1.8), (4.8, 28.4, 1.8), PINK, "head")
    m.w("wirbel_1", (-4.6, 25.2, 1.7), (4.0, 26.4, 2.2), WEISS, "head")
    m.w("wirbel_2", (3.8, 18.2, 1.7), (5.0, 26.4, 2.2), WEISS, "head")
    m.w("wirbel_3", (-4.6, 16.4, 1.7), (5.0, 17.6, 2.2), WEISS, "head")
    m.w("wirbel_4", (-5.6, 16.4, 1.7), (-4.4, 23.0, 2.2), WEISS, "head")
    glanzaugen(m, 22.4, 2.4)


@koerper("baguette", "Baguette", "Baguette")
def _(m):
    grund(m)
    beine(m, TWEED, TINTE, y1=6.4, innen=0.5, breit=1.5, tief=1.0)
    arme(m, TWEED, HAUT2, x=3.6, y1=17.4, breit=1.5, lang=6)
    m.w("kleidung_tuete", (-4.0, 5.8, -3.2), (4.0, 13.4, 3.2), STOFF, "koerper")
    m.w("tuetenrand", (-4.2, 12.8, -3.4), (4.2, 13.8, 3.4), WEISS, "koerper")
    kopf(m, 13, 28.6, 21.6, 3.0, 18.4)
    m.w("brot", (-3.4, 12.4, -2.8), (3.4, 26.8, 2.8), TWEED, "head")
    m.w("brot_spitze", (-2.4, 26.6, -2.0), (2.4, 28.6, 2.0), TWEED, "head")
    m.w("schnitt_1", (-3.6, 24.4, 2.0), (3.6, 25.6, 3.1), HAUT, "head", dreh=(0, 0, 22.5))
    m.w("schnitt_2", (-3.6, 15.2, 2.0), (3.6, 16.4, 3.05), HAUT, "head", dreh=(0, 0, 22.5))
    m.w("schnurrbart", (-2.4, 19.4, 2.8), (2.4, 20.2, 3.6), BRAUN, "head")


@koerper("croissant", "Croissant", "Croissant")
def _(m):
    grund(m)
    beine(m, TWEED, TINTE, y1=8.6, innen=0.6, breit=1.6, tief=1.0)
    arme(m, TWEED, HAUT2, x=5.0, y1=14.6, breit=1.5, lang=5)
    m.w("kleidung_halstuch", (-3.6, 8.0, -2.6), (3.6, 10.4, 3.4), STOFF, "koerper")
    kopf(m, 10, 23.0, 17.6, 4.0, 14.2)
    m.w("mitte", (-3.0, 10.0, -3.4), (3.0, 23.0, 3.8), HAUT2, "head")
    m.paar("lage_1", (-5.6, 10.6, -3.0), (-2.8, 21.8, 3.2), TWEED, "head")
    m.paar("lage_2", (-8.0, 9.2, -2.4), (-5.4, 18.6, 2.6), HAUT2, "head")
    m.paar("lage_3", (-9.8, 7.6, -1.8), (-7.8, 14.6, 2.2), TWEED, "head")
    m.paar("spitze", (-9.2, 5.6, -1.2), (-7.2, 8.0, 2.4), HAUT2, "head")
    m.w("schnurrbart", (-2.4, 15.0, 3.7), (2.4, 15.8, 4.5), BRAUN, "head")


@koerper("oyster", "Auster", "Oyster")
def _(m):
    grund(m)
    beine(m, HELL, TINTE, y1=7.6, innen=0.7, breit=1.5, tief=0.9)
    arme(m, HELL, WEISS, x=7.0, y1=13, breit=1.4, lang=4.6)
    m.w("schale_unten", (-7.4, 7.0, -4.4), (7.4, 10.2, 4.4), GRAU, "koerper")
    m.w("schale_unten_rand", (-8.0, 9.6, -4.8), (8.0, 11.0, 5.0), STAHL, "koerper")
    kopf(m, 11, 25.6, 16.0, 3.2, 13.0)
    m.w("fleisch", (-6.2, 10.8, -3.4), (6.2, 18.4, 3.0), HAUT, "head")
    m.w("schale_innen", (-6.8, 11.0, -4.4), (6.8, 24.0, -3.2), ROSA, "head")
    m.w("schale_hinten", (-7.6, 11.0, -5.6), (7.6, 24.2, -4.2), GRAU, "head")
    m.w("schale_kuppe", (-5.4, 24.0, -5.4), (5.4, 25.6, -3.0), STAHL, "head")
    for i, x in enumerate((-5.4, -1.0, 3.4)):
        m.w(f"rippe_{i}", (x, 11.4, -6.1), (x + 1.8, 24.0, -5.4), STAHL, "head")
    m.w("perle", (-1.7, 18.2, -1.6), (1.7, 21.6, 1.8), WEISS, "head")
    m.w("perle_glanz", (-0.9, 20.2, 1.7), (0.1, 21.0, 2.1), HELL, "head")
    m.w("kleidung_kissen", (-5.0, 17.8, -2.8), (5.0, 18.8, 2.4), STOFF, "head")


def tierkopf(m, fell, bauch, schnauze_z=1.6, oben=27.6):
    m.w("kopf", (-3.4, 21.0, -3.0), (3.4, oben, 3.0), fell, "head")
    m.w("schnauze", (-1.7, 22.0, 2.8), (1.7, 24.2, 3.0 + schnauze_z), bauch, "head")


@koerper("cat", "Katze", "Cat")
def _(m):
    mensch(m, hose=STAHL, schuhe=WEISS, hand=WEISS)
    kopf(m, 21, 27.6, 25.4, 3.1, 22.0, mund_b=1.3, augen_x=1.8, augengroesse=0.8, auge=GELB)
    tierkopf(m, STAHL, WEISS, 1.2)
    m.paar("pupille", (-2.0, 24.7, 3.2), (-1.6, 26.1, 3.45), SCHWARZ, "head")
    m.paar("ohr", (-3.6, 27.2, -1.0), (-1.2, 30.4, 0.6), STAHL, "head")
    m.paar("ohr_innen", (-3.0, 27.6, 0.5), (-1.8, 29.4, 0.9), ROSA, "head")
    m.w("nase", (-0.6, 23.6, 4.0), (0.6, 24.4, 4.6), ROSA, "head")
    m.paar("schnurrhaar_oben", (-5.4, 23.4, 3.4), (-1.7, 23.7, 3.7), WEISS, "head", dreh=(0, 0, -11.25))
    m.paar("schnurrhaar_unten", (-5.4, 22.5, 3.4), (-1.7, 22.8, 3.7), WEISS, "head", dreh=(0, 0, 11.25))
    m.w("schwanz_1", (-0.8, 9.6, -6.4), (0.8, 11.2, -2.0), STAHL, "koerper")
    m.w("schwanz_2", (-0.8, 9.6, -7.6), (0.8, 18.4, -6.2), STAHL, "koerper")
    m.w("schwanz_3", (-0.9, 18.0, -7.8), (0.9, 20.6, -6.0), WEISS, "koerper")


@koerper("rabbit", "Hase", "Rabbit")
def _(m):
    mensch(m, hose=HELL, schuhe=WEISS, hand=WEISS)
    kopf(m, 21, 27.6, 25.2, 3.1, 22.0, mund_b=1.2, augen_x=2.0)
    tierkopf(m, WEISS, HELL, 1.0)
    m.paar("ohr", (-2.9, 27.2, -1.0), (-0.7, 35.6, 0.6), WEISS, "head", dreh=(0, 0, 11.25), um=(-1.6, 27.4, 0))
    m.paar("ohr_innen", (-2.4, 28.2, 0.5), (-1.2, 34.4, 0.9), ROSA, "head", dreh=(0, 0, 11.25), um=(-1.6, 27.4, 0))
    m.w("nase", (-0.6, 23.7, 3.9), (0.6, 24.5, 4.4), ROSA, "head")
    m.w("zaehne", (-0.8, 20.8, 3.4), (0.8, 22.4, 3.9), WEISS, "head")
    m.paar("backe", (-3.0, 22.0, 2.9), (-1.6, 23.6, 3.6), WEISS, "head")
    m.w("puschel", (-1.6, 9.8, -4.4), (1.6, 12.8, -1.8), WEISS, "koerper")
    glanzaugen(m, 25.2, 3.1, 2.0)


@koerper("duck", "Ente", "Duck")
def _(m):
    grund(m)
    m.paar("bein", (-2.6, 1.4, -0.7), (-1.2, 6.6, 0.7), ORANGE, "koerper")
    m.paar("schuh", (-3.8, 0, -1.4), (-0.3, 1.6, 3.6), ORANGE, "koerper")
    m.w("rumpf", (-4.8, 6.0, -5.0), (4.8, 15.4, 3.8), GELB, "koerper")
    m.w("brust", (-4.0, 7.4, 3.4), (4.0, 14.8, 5.0), GELB, "koerper")
    m.w("buerzel", (-2.6, 12.0, -7.6), (2.6, 16.2, -4.6), GELB, "koerper", dreh=(22.5, 0, 0))
    m.w("kleidung_schal", (-3.8, 14.8, -3.0), (3.8, 17.0, 3.6), STOFF, "koerper")
    m.w("kleidung_schal_ende", (1.2, 10.4, 4.6), (3.4, 15.4, 5.6), STOFF, "koerper")
    arme(m, GOLD, GELB, x=4.6, y1=14.6, breit=1.4, lang=5.4)
    kopf(m, 17, 25.4, 22.4, 3.2, 19.8, mund_b=1.7, augen_x=2.0, lippe=ORANGE)
    m.w("kopf", (-3.6, 16.8, -3.2), (3.6, 25.4, 3.1), GELB, "head")
    m.w("schnabel", (-2.4, 19.8, 3.0), (2.4, 21.2, 6.0), ORANGE, "head")
    m.w("tolle", (-0.7, 25.2, -1.2), (0.7, 27.4, 0.4), GELB, "head", dreh=(22.5, 0, 0))
    glanzaugen(m, 22.4, 3.2, 2.0)


@koerper("donkey", "Esel", "Donkey")
def _(m):
    mensch(m, hose=GRAU, schuhe=TINTE, hand=TINTE)
    kopf(m, 21, 28.4, 26.2, 3.1, 22.2, mund_b=1.6, augen_x=2.2, lippe=HELL)
    m.w("kopf", (-3.2, 21.4, -3.0), (3.2, 28.4, 3.0), GRAU, "head")
    m.w("maul", (-2.6, 21.6, 2.8), (2.6, 24.6, 6.0), HELL, "head")
    m.paar("nuester", (-1.6, 23.2, 5.9), (-0.8, 24.0, 6.2), STAHL, "head")
    m.paar("ohr", (-3.4, 27.8, -1.2), (-1.4, 34.6, 0.4), GRAU, "head", dreh=(0, 0, 22.5), um=(-2.2, 28, 0))
    m.paar("ohr_innen", (-2.9, 28.8, 0.3), (-1.9, 33.4, 0.7), ROSA, "head", dreh=(0, 0, 22.5), um=(-2.2, 28, 0))
    m.w("maehne", (-0.8, 22.0, -4.0), (0.8, 30.0, 1.4), STAHL, "head")
    m.w("schwanz", (-0.4, 4.6, -3.4), (0.4, 11.0, -2.4), GRAU, "koerper")
    m.w("quaste", (-0.9, 3.0, -3.8), (0.9, 5.4, -2.0), STAHL, "koerper")


@koerper("werewolf", "Werwolf", "Werewolf")
def _(m):
    mensch(m, hose=MARINE, schuhe=BRAUN, hand=BRAUN)
    kopf(m, 21, 27.6, 25.6, 3.1, 22.4, mund_b=1.5, augen_x=1.8, auge=GELB, lippe=BRAUN)
    m.w("kopf", (-3.4, 21.0, -3.0), (3.4, 27.6, 3.0), BRAUN, "head")
    m.w("haut_haelfte", (0.0, 21.6, 1.0), (3.5, 27.0, 3.08), HAUT2, "head")
    m.w("schnauze", (-1.5, 22.6, 2.8), (1.5, 24.6, 6.0), BRAUN, "head")
    m.w("nase", (-0.8, 24.0, 5.7), (0.8, 25.0, 6.4), SCHWARZ, "head")
    m.paar("fang", (-1.4, 21.4, 4.8), (-0.9, 22.8, 5.4), WEISS, "head")
    m.paar("ohr", (-3.6, 27.2, -1.0), (-1.4, 30.6, 0.6), BRAUN, "head")
    m.paar("backenfell", (-4.4, 21.4, -2.0), (-3.2, 25.0, 1.4), BRAUN, "head")
    m.w("brustfell", (-1.6, 16.6, 2.0), (1.6, 21.2, 2.7), BRAUN, "koerper")
    m.paar("fell_arm", (-6.2, 11.3, -1.55), (-3.85, 14.4, 1.55), BRAUN, "koerper")
    m.w("riss", (-3.0, 13.0, 2.1), (-1.6, 15.6, 2.4), BRAUN, "koerper", dreh=(0, 0, 22.5))
    m.w("schwanz", (-1.2, 5.6, -5.0), (1.2, 11.6, -2.6), BRAUN, "koerper", dreh=(22.5, 0, 0), um=(0, 11, -2.4))


@koerper("alien", "Außerirdischer", "Alien")
def _(m):
    mensch(m, hose=SILBER, schuhe=STAHL, hand=HELLGRUEN)
    m.w("guertel", (-4.2, 11.8, -2.4), (4.2, 13.0, 2.4), SILBER, "koerper")
    m.w("abzeichen", (1.4, 16.6, 2.1), (3.2, 18.4, 2.6), CYAN, "koerper", dreh=(0, 0, 45))
    kopf(m, 21, 29.0, 25.0, 3.1, 22.2, mund_b=1.0, augen_x=1.6, augengroesse=1.1)
    m.w("kopf", (-3.0, 21.2, -2.8), (3.0, 24.4, 3.0), HELLGRUEN, "head")
    m.w("schaedel", (-4.2, 24.0, -3.8), (4.2, 29.0, 3.05), HELLGRUEN, "head")
    m.paar("fuehler", (-2.4, 28.8, -0.3), (-1.8, 32.2, 0.3), HELLGRUEN, "head", dreh=(0, 0, 22.5), um=(-2, 29, 0))
    m.paar("fuehler_kugel", (-4.2, 31.4, -0.9), (-2.4, 33.2, 0.9), NEONGRUEN, "head")
    glanzaugen(m, 25.2, 3.15)


@koerper("sumo", "Sumoringer", "Sumo wrestler")
def _(m):
    grund(m)
    m.paar("haut_bein", (-5.0, 1.8, -2.4), (-0.6, 9.4, 2.4), HAUT, "koerper")
    m.paar("haut_schuh", (-5.1, 0, -2.4), (-0.6, 2.0, 3.6), HAUT, "koerper")
    m.w("haut_bauch", (-6.6, 9.6, -4.0), (6.6, 17.4, 5.0), HAUT, "koerper")
    m.w("haut_brust", (-6.0, 17.0, -3.4), (6.0, 21.4, 3.6), HAUT, "koerper")
    m.w("nabel", (-0.4, 13.2, 4.9), (0.4, 14.0, 5.15), HAUT3, "koerper")
    m.w("kleidung_mawashi", (-6.8, 8.4, -4.2), (6.8, 11.4, 5.2), STOFF, "koerper")
    m.w("kleidung_schurz", (-1.8, 4.4, 4.0), (1.8, 9.4, 5.3), STOFF, "koerper")
    m.paar("haut_arm", (-8.8, 12.4, -1.8), (-5.8, 21.0, 1.8), HAUT, "koerper")
    m.paar("haut_hand", (-8.6, 10.2, -1.5), (-6.0, 12.6, 1.5), HAUT, "koerper")
    m.gruppe("hand_socket", (-7.4, 10.6, 0.5), "koerper")
    kopf(m, 21, 27.6, 25.0, 3.4, 22.8, mund_b=1.6)
    m.w("haut_kopf", (-3.6, 21.2, -3.2), (3.6, 27.6, 3.3), HAUT, "head")
    m.w("haut_nase", (-0.6, 23.6, 3.2), (0.6, 24.8, 4.0), HAUT, "head")
    m.paar("haut_backe", (-4.2, 21.6, -1.0), (-3.4, 24.2, 2.8), HAUT, "head")
    m.w("haar", (-3.7, 26.4, -3.4), (3.7, 28.2, 2.6), TINTE, "head")
    m.w("haar_hinten", (-3.7, 23.4, -3.7), (3.7, 27.0, -2.8), TINTE, "head")
    m.w("haar_knoten", (-0.9, 28.0, -2.6), (0.9, 29.6, 1.4), TINTE, "head")


@koerper("genie", "Flaschengeist", "Genie")
def _(m):
    grund(m)
    m.w("rauch_1", (-3.6, 8.6, -2.2), (3.6, 12.4, 2.2), BLAU, "koerper")
    m.w("rauch_2", (-2.4, 5.6, -1.6), (3.2, 8.8, 1.8), BLAU, "koerper")
    m.w("rauch_3", (-0.6, 3.0, -1.2), (3.4, 5.8, 1.4), BLAU, "koerper")
    m.w("rauch_4", (1.0, 1.2, -0.8), (4.8, 3.2, 1.0), BLAU, "koerper")
    m.w("lampe", (2.6, 0.0, -1.6), (7.0, 1.8, 1.6), GOLD, "koerper")
    m.w("lampe_tuelle", (6.8, 1.0, -0.6), (9.0, 2.0, 0.6), GOLD, "koerper")
    m.w("guertel", (-4.2, 11.8, -2.5), (4.2, 13.4, 2.6), GOLD, "koerper")
    m.w("rumpf", (-4.4, 13.2, -2.3), (4.4, 21.2, 2.4), BLAU, "koerper")
    m.paar("kleidung_weste", (-4.7, 13.4, -2.6), (-2.0, 21.4, 2.8), STOFF, "koerper")
    arme(m, BLAU, BLAU, x=4.4, y1=20.6, breit=2.4)
    m.paar("reif_arm", (-7.0, 12.0, -1.6), (-4.2, 13.4, 1.6), GOLD, "koerper")
    kopf(m, 21, 27.6, 25.2, 3.1, 22.8)
    m.w("kopf", (-3.1, 21.4, -3.0), (3.1, 27.6, 3.0), BLAU, "head")
    m.w("nase", (-0.6, 23.6, 2.9), (0.6, 24.8, 3.8), BLAU, "head")
    m.w("zopf_band", (-0.9, 27.4, -1.4), (0.9, 28.4, 0.4), GOLD, "head")
    m.w("zopf", (-0.7, 28.2, -1.8), (0.7, 32.0, -0.2), TINTE, "head", dreh=(-22.5, 0, 0), um=(0, 28.2, -1))
    m.w("bart", (-0.7, 19.0, 2.4), (0.7, 21.6, 3.4), TINTE, "head")
    m.paar("ohrring", (-3.6, 22.4, -0.6), (-3.0, 23.6, 0.6), GOLD, "head")


@koerper("bee", "Biene", "Bee")
def _(m):
    grund(m)
    beine(m, TINTE, TINTE, y1=8.6, innen=0.8, breit=1.5, tief=0.9)
    for i in range(4):
        b = (3.6, 4.6, 4.6, 3.8)[i]
        m.w(f"ring_{i}", (-b, 7.8 + i * 3.0, -b * 0.75), (b, 10.9 + i * 3.0, b * 0.75), GELB if i % 2 else TINTE, "koerper")
    m.w("stachel", (-0.5, 7.0, -4.6), (0.5, 8.4, -2.4), TINTE, "koerper", dreh=(22.5, 0, 0))
    m.paar("fluegel", (-9.6, 14.6, -3.4), (-2.0, 21.4, -2.9), HELL, "koerper", dreh=(0, 0, -22.5), um=(-2, 18, -3))
    m.paar("fluegel_unten", (-7.6, 10.4, -3.4), (-2.0, 15.0, -2.9), HELL, "koerper", dreh=(0, 0, 22.5), um=(-2, 14, -3))
    m.w("kleidung_schaerpe", (-1.0, 7.6, 3.2), (1.0, 21.4, 3.8), STOFF, "koerper", dreh=(0, 0, 22.5))
    arme(m, TINTE, TINTE, x=3.9, y1=19, breit=1.4, lang=6)
    kopf(m, 20, 27.4, 24.6, 3.3, 21.8, augen_x=2.0, augengroesse=0.9)
    m.w("kopf", (-3.5, 20.0, -3.0), (3.5, 27.4, 3.2), GELB, "head")
    m.paar("fuehler", (-3.4, 26.6, 1.8), (-2.8, 30.6, 2.4), TINTE, "head", dreh=(0, 0, 22.5), um=(-3, 27, 2))
    m.paar("wange", (-3.3, 22.2, 3.1), (-2.2, 23.0, 3.4), ORANGE, "head")
    glanzaugen(m, 24.6, 3.3, 2.0)


@koerper("moth", "Motte", "Moth")
def _(m):
    grund(m)
    beine(m, TWEED, BRAUN, y1=8.6, innen=0.8, breit=1.5, tief=0.9)
    m.w("rumpf", (-3.4, 8.0, -2.4), (3.4, 18.4, 2.4), TWEED, "koerper")
    m.w("ring_1", (-3.6, 10.0, -2.6), (3.6, 11.4, 2.6), HAUT, "koerper")
    m.w("ring_2", (-3.6, 13.0, -2.6), (3.6, 14.4, 2.6), HAUT, "koerper")
    m.w("pelzkragen", (-4.6, 17.4, -3.4), (4.6, 21.0, 3.4), WEISS, "koerper")
    m.paar("kleidung_fluegel", (-11.4, 11.6, -3.6), (-2.0, 22.0, -2.8), STOFF, "koerper", dreh=(0, 0, -11.25), um=(-2, 17, -3))
    m.paar("fluegel_unten", (-8.6, 4.8, -3.5), (-2.0, 12.4, -2.9), TWEED, "koerper")
    m.paar("augenfleck", (-8.8, 15.4, -2.9), (-5.6, 18.6, -2.4), GELB, "koerper")
    m.paar("augenfleck_mitte", (-7.8, 16.4, -2.5), (-6.6, 17.6, -2.2), BRAUN, "koerper")
    arme(m, TWEED, BRAUN, x=3.6, y1=17.4, breit=1.4, lang=6)
    kopf(m, 21, 27.4, 24.4, 3.3, 22.0, mund_b=1.2, augen_x=2.0, augengroesse=1.0)
    m.w("kopf", (-3.4, 20.8, -2.8), (3.4, 27.4, 3.2), HAUT, "head")
    for i, y in enumerate((28.2, 30.0, 31.8)):
        m.paar(f"feder_{i}", (-6.6 + i * 0.4, y - 0.4, 0.4), (-2.8 - i * 0.8, y + 0.4, 0.9), TWEED, "head")
    m.paar("fuehler", (-3.6, 26.8, 0.3), (-3.0, 32.4, 0.9), TWEED, "head", dreh=(0, 0, 22.5), um=(-3, 27, 0.6))
    glanzaugen(m, 24.4, 3.3, 2.0)


# ---------- Ausgabe ----------

def main() -> None:
    wahl = sys.argv[1:] or list(MODELLE)
    wuerfel = 0
    for name in wahl:
        m = Modell(name)
        MODELLE[name][0](m)
        m.schreiben()
        wuerfel += len(m.wuerfel)
    pfad = ROOT / "game" / "data" / "props" / "props.json"
    daten = json.loads(pfad.read_text(encoding="utf-8"))
    bekannt = {(p["kind"], p["id"]) for p in daten["props"]}
    for _, art, id_, de, en, slot in MODELLE.values():
        if (art, id_) not in bekannt:
            daten["props"].append({"id": id_, "kind": art, "slot": slot, "name": {"de": de, "en": en}})
    pfad.write_text(json.dumps(daten, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(f">> {len(wahl)} Modelle, {wuerfel} Würfel")


if __name__ == "__main__":
    main()
