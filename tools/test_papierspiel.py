"""Tests für tools/papierspiel.py: python3 -m unittest discover -s tools -p "test_*.py"."""
from __future__ import annotations

import csv
import random
import re
import shutil
import sys
import tempfile
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import papierspiel as ps  # noqa: E402

ROOT = Path(__file__).resolve().parents[1]


class PapierspielTest(unittest.TestCase):
    def test_jede_karte_aus_den_daten_wird_gedruckt(self) -> None:
        stapel = ps.stapel_karten("komplett", 1)
        rollen = {k.id for k in stapel["roles"] + stapel["animal_roles"]}
        self.assertEqual(rollen, {c["id"] for c in ps.load("roles")})
        self.assertTrue(stapel["animal_roles"])
        for name in ("excuses", "secret_goals", "bouncer_orders", "jokers", "clubs"):
            ids = {k.id for k in stapel[name]}
            self.assertEqual(ids, {c["id"] for c in ps.load(name)}, name)

    def test_seiten_haben_einen_stapel_und_neun_plaetze(self) -> None:
        plan = ps.seitenplan(ps.stapel_karten("komplett", 1))
        for name, karten in plan:
            self.assertEqual(len(karten), ps.PRO_SEITE)
            self.assertTrue(all(k.stapel == name for k in karten))

    def test_rueckseite_spiegelt_die_spalten(self) -> None:
        self.assertEqual([ps.gespiegelt(i) for i in range(9)], [2, 1, 0, 5, 4, 3, 8, 7, 6])

    def test_start_umfang_reicht_fuer_acht_im_zoo(self) -> None:
        stapel = ps.stapel_karten("start", 1)
        self.assertEqual(len(stapel["roles"]), ps.START_UMFANG["roles"])
        self.assertEqual(len(stapel["animal_roles"]), ps.START_UMFANG["animal_roles"])
        self.assertGreaterEqual(len(stapel["animal_roles"]), 8)

    def test_akte_wie_nachtplan(self) -> None:
        self.assertEqual(ps.akte(3), ["Warm-up", "Peak-Time ×2", "Afterhour"])
        self.assertEqual(ps.akte(5), ["Warm-up", "Warm-up", "Peak-Time ×2", "Peak-Time ×2", "Afterhour"])
        self.assertEqual(ps.akte(8).count("Peak-Time ×2"), 3)

    def test_regelheft_endet_vor_den_hinweisen(self) -> None:
        regeln = ps.regeln_dokument()
        self.assertIn("Spielregel für den Tisch", regeln)
        self.assertNotIn("Hinweise zur Fassung", regeln)

    def test_erzeugen_schreibt_alle_dateien(self) -> None:
        ziel = Path(tempfile.mkdtemp())
        try:
            pfade = ps.erzeugen("start", 1, beschnitt=True, ziel=ziel)
            self.assertEqual({p.name for p in pfade}, {"karten.html", "rueckseiten.html", "karten-beidseitig.html", "boegen.html",
                                                      "regeln.html", "karten-druckerei.html", "rueckseiten-druckerei.html"})
        finally:
            shutil.rmtree(ziel)

    # ---------- Inhalt der Karten (Prüfung 30.12.2026: Die Tests oben bemerkten 3 von 16 absichtlichen Fehlern) ----------

    def test_tischtexte_ersetzen_die_steam_texte(self) -> None:
        stapel = ps.stapel_karten("komplett", 1)
        texte = {k.id: k.text for k in stapel["secret_goals"] + stapel["clubs"]}
        self.assertTrue(ps.PAPIER_TEXTE)
        for karten_id, text in ps.PAPIER_TEXTE.items():
            self.assertEqual(texte[karten_id], text, karten_id)
        for karten_id, text in texte.items():
            self.assertNotRegex(text, r"Mikro|Bildschirm|Knopf", karten_id)

    def test_tiere_liegen_im_tierstapel(self) -> None:
        stapel = ps.stapel_karten("komplett", 1)
        tiere = {c["id"] for c in ps.load("roles") if "animal" in (c.get("tags") or [])}
        self.assertEqual({k.id for k in stapel["animal_roles"]}, tiere)
        self.assertFalse(tiere & {k.id for k in stapel["roles"]})

    def test_rollen_zeigen_ihre_merkmale(self) -> None:
        for c in ps.load("roles"):
            erwartet = [ps.MERKMALE[x] for x in c.get("tags") or []] or [ps.OHNE_MERKMAL]
            self.assertEqual(ps.rolle(c).marken, erwartet, c["id"])

    def test_merkmale_heissen_wie_im_steam_spiel(self) -> None:
        with (ROOT / "game/locale/texts.csv").open(encoding="utf-8", newline="") as datei:
            namen = {z["keys"][4:].lower(): z["de"] for z in csv.DictReader(datei) if z["keys"].startswith("TAG_")}
        self.assertEqual(ps.MERKMALE, namen)

    def test_auftraege_zeigen_zeichen_und_pruefung(self) -> None:
        for c in ps.load("bouncer_orders"):
            karte = ps.auftrag(c)
            self.assertEqual(karte.marken, [ps.ZEICHEN[x] for x in c.get("tags") or []], c["id"])
            for (kopf, text, prueft), regel in zip(karte.abschnitte, (c["ban"], c["duty"])):
                self.assertEqual(text, regel["text"]["de"])
                if regel["check"] == "tag":
                    self.assertEqual(prueft, f"prüft: Rollenkarte ({ps.MERKMALE[regel['tag']]})", c["id"])
                else:
                    self.assertEqual(prueft, "prüft: die Gruppe", c["id"])

    def test_ausreden_haben_drei_stichworte(self) -> None:
        for c in ps.load("excuses"):
            self.assertEqual(ps.ausrede(c).zeilen, c["emergency"]["de"], c["id"])
            self.assertEqual(len(ps.ausrede(c).zeilen), 3, c["id"])

    def test_fuss_zeigt_eine_nummer_statt_der_id(self) -> None:
        for name, karten in ps.stapel_karten("komplett", 1).items():
            for k in karten:
                if k.id:
                    self.assertRegex(k.fuss, r"^[A-ZÄÖÜ][a-zäöü]+ \d+$", k.id)

    def test_clubkarten_nennen_ausschluss_und_sonderfaelle(self) -> None:
        benutzt = {x for o in ps.load("bouncer_orders") for x in o.get("tags") or []}
        for c in ps.load("clubs"):
            hinweis = ps.club(c).hinweis
            for tag in c.get("excludes_order_tags") or []:
                # Ein Zeichen, das auf keinem Auftrag steht, schickt den Türsteher auf die Suche nach nichts.
                (self.assertIn if tag in benutzt else self.assertNotIn)(ps.ZEICHEN[tag], hinweis, c["id"])
            if c["id"] == "club.zoo_after_hours":
                self.assertIn("Tierstapel", hinweis)
            if c.get("codewords"):
                self.assertIn("Codewort-Karten", hinweis)

    def test_spielmaterial_reicht_fuer_acht(self) -> None:
        titel = [k.titel for k in ps.material()]
        codewoerter = next(c["codewords"] for c in ps.load("clubs") if c.get("codewords"))
        self.assertEqual(titel.count("Codewort · geheim"), len(codewoerter))
        self.assertGreaterEqual(titel.count("Kein Codewort · geheim"), 7)   # 7 Gäste, einer hat das Codewort: 6 nötig
        self.assertGreaterEqual(titel.count("Beschwerde"), 8)               # eine je Person
        for einzeln in ("Türsteher", "Peak-Time · 01:00", "Afterhour · 04:00", "Praktikant"):
            self.assertEqual(titel.count(einzeln), 1, einzeln)
        self.assertGreaterEqual(len(ps.load("jokers")), 8 + 7)             # ein Joker je Person, Chaos-Karte je Gast

    def test_startsatz_deckt_merkmale_und_clubs(self) -> None:
        clubs = [c for c in ps.load("clubs") if c["id"] in ps.START_CLUBS]
        self.assertEqual(len(clubs), 5)
        for seed in range(1, 6):
            rng = random.Random(seed)
            auftraege = ps.start_auftraege(ps.load("bouncer_orders"), rng)
            rollen = ps.start_rollen(ps.load("roles"), auftraege, rng)
            for c in clubs:
                passend = [o for o in auftraege if not set(o.get("tags") or []) & set(c.get("excludes_order_tags") or [])]
                self.assertGreaterEqual(len(passend), 6, f"{c['id']} mit Seed {seed}")
                # E-20: Liegt kein Merkmal am Tisch, braucht der Türsteher drei Aufträge nur über Gesagtes.
                self.assertGreaterEqual(sum(1 for o in passend if ps.immer_passend(o)), 3, f"{c['id']} mit Seed {seed}")
            for tag in ps.gepruefte_merkmale(auftraege) - {"animal"}:
                anzahl = sum(1 for r in rollen if tag in (r.get("tags") or []))
                self.assertGreaterEqual(anzahl, 4, f"{tag} mit Seed {seed}")

    def test_startsatz_zieht_neu_wenn_ein_club_zu_wenige_auftraege_hat(self) -> None:
        # Mit den echten Daten reicht fast jede Auswahl. Hier passen zwei von drei Aufträgen nicht in den Zoo.
        echte = ps.load("bouncer_orders")
        knapp = [dict(o, id=f"order.test_{i}", tags=["needs_humans"] if i % 3 else []) for i, o in enumerate(echte)]
        zoo = next(c for c in ps.load("clubs") if c["id"] == "club.zoo_after_hours")
        for seed in range(1, 21):
            wahl = ps.start_auftraege(knapp, random.Random(seed))
            passend = [o for o in wahl if not set(o["tags"]) & set(zoo["excludes_order_tags"])]
            self.assertGreaterEqual(len(passend), 6, f"Seed {seed}")
        # Und hier regeln nur vier Aufträge allein Gesagtes: Drei davon müssen trotzdem im Satz liegen (E-20).
        mit_merkmal = [o for o in echte if not ps.immer_passend(o)]
        selten = mit_merkmal + [o for o in echte if ps.immer_passend(o)][:4]
        for seed in range(1, 21):
            wahl = ps.start_auftraege(selten, random.Random(seed))
            for c in (c for c in ps.load("clubs") if c["id"] in ps.START_CLUBS):
                frei = [o for o in wahl if ps.immer_passend(o) and not set(o.get("tags") or []) & set(c.get("excludes_order_tags") or [])]
                self.assertGreaterEqual(len(frei), 3, f"{c['id']} mit Seed {seed}")

    # ---------- Regelheft und Spielhilfe gegen den Kern ----------

    def test_punkte_wie_im_kern(self) -> None:
        kern = dict(re.findall(r"public const int (\w+) = (-?\d+);", (ROOT / "core/Scoring/ScoreTable.cs").read_text(encoding="utf-8")))
        p = {name: int(wert) for name, wert in kern.items()}
        regeln = ps.REGELN.read_text(encoding="utf-8").split("<!-- ende-regelheft -->")[0]
        for zeile in (f"| Du kommst rein | +{p['Admitted']} |", f"| Dein Geheimziel ist erfüllt | +{p['SecretGoal']} |",
                      f"| Du warst draußen und hast den Auftrag erraten | +{p['GuessedOrder']} |",
                      f"| Jeder Kommt-rein-Tipp, der stimmt | +{p['CorrectBet']} |", f"| Publikumsliebling | +{p['Favorite']} |",
                      f"| Türsteher: Auftrag eingehalten | +{p['BouncerKept']} |",
                      f"höchstens die Hälfte der Abgewiesenen hat den Auftrag erraten | +{p['BouncerUndetected']} zusätzlich |",
                      f"Bestechungs-Joker eines Gastes, den du reingelassen hast | +{p['Bribe']} |",
                      f"| Beim Bruch der Clubregel erwischt (Mehrheit) | −{-p['ClubReport']} |"):
            self.assertIn(zeile, regeln)
        self.assertEqual(p["PeakMultiplier"], 2)
        self.assertIn("| Peak-Time | alle Punkte der Runde doppelt |", regeln)
        hilfe = " ".join(ps.PUNKTE)
        for stueck in (f"Rein +{p['Admitted']}", f"Geheimziel +{p['SecretGoal']}", f"Auftrag erraten +{p['GuessedOrder']}",
                       f"Tipp +{p['CorrectBet']} je Treffer", f"Publikumsliebling +{p['Favorite']}",
                       f"hält Auftrag +{p['BouncerKept']}", f"errät ihn +{p['BouncerUndetected']}", f"Bestechung +{p['Bribe']}",
                       f"Clubregel gebrochen −{-p['ClubReport']}", "alles doppelt"):
            self.assertIn(stueck, hilfe)

    def test_redezeit_und_plaetze_wie_im_kern(self) -> None:
        kern = (ROOT / "core/Round/PleaTiming.cs").read_text(encoding="utf-8")
        zeiten = re.search(r"<= 4 => (\d+),\s*<= 6 => (\d+),\s*_ => (\d+),", kern)
        self.assertIsNotNone(zeiten)
        self.assertIn("Check(players) <= 4 ? 1 : 2", kern)
        regeln = ps.REGELN.read_text(encoding="utf-8")
        for personen, sekunden, plaetze in zip(("3 bis 4", "5 bis 6", "7 bis 8"), zeiten.groups(), ("1 Gast", "2 Gäste", "2 Gäste")):
            self.assertIn(f"| {personen} | {sekunden} Sekunden | {plaetze} |", regeln)


if __name__ == "__main__":
    unittest.main()
