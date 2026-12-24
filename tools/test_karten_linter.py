"""Tests für tools/karten_linter.py: python3 -m unittest discover -s tools -p "test_*.py"."""
from __future__ import annotations

import contextlib
import io
import json
import shutil
import sys
import tempfile
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import karten_linter  # noqa: E402


class KartenLinterTest(unittest.TestCase):
    def setUp(self) -> None:
        self.tmp = Path(tempfile.mkdtemp())
        shutil.copytree(karten_linter.DATA, self.tmp / "data")
        self.data = self.tmp / "data"

    def tearDown(self) -> None:
        shutil.rmtree(self.tmp)

    def aendere(self, datei: str, aenderung) -> None:
        pfad = self.data / datei
        daten = json.loads(pfad.read_text(encoding="utf-8"))
        aenderung(daten)
        pfad.write_text(json.dumps(daten, ensure_ascii=False), encoding="utf-8")

    def main(self, *args: str) -> int:
        # Ausgabe schlucken: die absichtlich kaputten Daten sollen im Testlog nicht wie ein echter Fehler aussehen
        with contextlib.redirect_stdout(io.StringIO()):
            return karten_linter.main(["--data", str(self.data), *args])

    def fehler(self) -> list[str]:
        return karten_linter.linte(self.data)[0].fehler

    def warnungen(self) -> list[str]:
        return karten_linter.linte(self.data)[0].warnungen

    def test_startdeck_ohne_fehler(self) -> None:
        self.assertEqual([], self.fehler())
        self.assertEqual(0, self.main())

    def test_doppelte_id_ist_fehler(self) -> None:
        self.aendere("decks/roles.json", lambda d: d["cards"].append(dict(d["cards"][0], text={"de": "Neu", "en": "New"})))
        self.assertTrue(any("doppelte ID" in f for f in self.fehler()))
        self.assertEqual(1, self.main())

    def test_doppelter_text_ist_fehler(self) -> None:
        self.aendere("decks/roles.json", lambda d: d["cards"].append(dict(d["cards"][0], id="role.copy")))
        self.assertTrue(any("gleicher Text" in f for f in self.fehler()))

    def test_zu_langer_text_ist_fehler(self) -> None:
        self.aendere("decks/secret_goals.json", lambda d: d["cards"][0]["text"].update(de="Sag " + "sehr " * 30 + "viel."))
        self.assertTrue(any("Kartenbox" in f for f in self.fehler()))

    def test_fehlende_sprache_und_stichworte(self) -> None:
        def kaputt(d):
            del d["cards"][0]["text"]["en"]
            d["cards"][1]["emergency"]["de"] = ["nur eins"]
        self.aendere("decks/excuses.json", kaputt)
        f = self.fehler()
        self.assertTrue(any("text.en" in x for x in f))
        self.assertTrue(any("genau 3" in x for x in f))

    def test_unbekanntes_tag_und_club_ohne_auftrag(self) -> None:
        self.aendere("decks/roles.json", lambda d: d["cards"][0]["tags"].append("glitzer"))
        self.aendere("clubs/clubs.json", lambda d: d["clubs"][0].update(excludes_order_tags=list(json.loads((self.data / "decks/tags.json").read_text(encoding="utf-8"))["order_tags"])))
        self.aendere("decks/bouncer_orders.json", lambda d: [k.update(tags=["address_du"]) for k in d["cards"]])
        f = self.fehler()
        self.assertTrue(any("glitzer" in x for x in f))
        self.assertTrue(any("kein Türsteher-Auftrag" in x for x in f))

    def test_deutsche_anfuehrungszeichen(self) -> None:
        self.aendere("decks/secret_goals.json", lambda d: d["cards"][0]["text"].update(de='Sag "Karotte".'))
        self.assertTrue(any("gerade Anführungszeichen" in f for f in self.fehler()))

    def test_stil_und_marken_sind_warnungen(self) -> None:
        self.aendere("decks/roles.json", lambda d: d["cards"][0]["text"].update(
            de="Pinguin – mit Nutella", en="Penguin, a vibrant testament"))
        w = self.warnungen()
        self.assertTrue(any("Gedankenstrich" in x for x in w))
        self.assertTrue(any("Nutella" in x for x in w))
        self.assertTrue(any("KI-Markerwort" in x for x in w))
        self.assertEqual([], self.fehler())
        self.assertEqual(1, self.main("--strict"))

    def test_kaputtes_json(self) -> None:
        (self.data / "decks/jokers.json").write_text("{", encoding="utf-8")
        self.assertTrue(any("kein gültiges JSON" in f for f in self.fehler()))

    def test_unbekanntes_prop_ist_fehler(self) -> None:
        self.aendere("decks/roles.json", lambda d: d["cards"][0]["props"].update(hat="glitzerhut"))
        self.assertTrue(any("glitzerhut" in f and "props.json" in f for f in self.fehler()))

    def test_tag_folgt_prop(self) -> None:
        def kaputt(d):
            rollen = {k["id"]: k for k in d["cards"]}
            rollen["role.grumpy_dj"]["tags"].append("hat")  # Kopfhörer sind kein Hut
            rollen["role.seasick_pirate"]["tags"].append("glasses")  # Augenklappe ist keine Brille
            rollen["role.vr_gamer"]["tags"].remove("mask")  # VR-Headset verdeckt das Gesicht
        self.aendere("decks/roles.json", kaputt)
        f = self.fehler()
        self.assertTrue(any("role.grumpy_dj" in x and "headphones" in x for x in f))
        self.assertTrue(any("role.seasick_pirate" in x and "eye_patch" in x for x in f))
        self.assertTrue(any("role.vr_gamer" in x and "mask" in x for x in f))

    def test_fehlender_koerper_ist_nur_hinweis(self) -> None:
        b, _ = karten_linter.linte(self.data)
        self.assertFalse(any("Körper" in f for f in b.fehler + b.warnungen))

    def test_figur_mit_unbekannter_frisur_ist_fehler(self) -> None:
        self.aendere("props/figures.json", lambda d: d["figures"]["role.tired_vampire"].update(hair="gibt_es_nicht"))
        self.assertTrue(any("gibt_es_nicht" in f for f in self.fehler()))

    def test_rolle_ohne_aussehen_ist_warnung(self) -> None:
        self.aendere("props/figures.json", lambda d: d["figures"].pop("role.tired_vampire"))
        self.assertEqual([], self.fehler())
        self.assertTrue(any("figures.json" in w and "tired_vampire" in w for w in self.warnungen()))

    def test_zu_wenige_karten_fuer_8_spieler(self) -> None:
        self.aendere("decks/secret_goals.json", lambda d: d.update(cards=d["cards"][:5]))
        self.assertTrue(any("8 Spielern" in f for f in self.fehler()))

    def test_stream_safe_deck_zu_klein_ist_warnung(self) -> None:
        self.aendere("decks/secret_goals.json", lambda d: [c.update(stream_safe=False) for c in d["cards"][3:]])
        self.assertEqual([], self.fehler())
        self.assertTrue(any("Stream-Safe-Deck" in w for w in self.warnungen()))

    def test_zoo_braucht_genug_tiere(self) -> None:
        self.aendere("decks/roles.json", lambda d: [c["tags"].remove("animal") for c in d["cards"] if "animal" in c["tags"]][:0])
        self.assertTrue(any("Zoo" in f for f in self.fehler()))

    def test_umfang_bericht(self) -> None:
        zeilen = karten_linter.umfang_bericht(self.data)
        self.assertTrue(any(z.startswith("| roles |") and "| 300 |" in z for z in zeilen))
        self.assertEqual(0, self.main("--umfang"))


if __name__ == "__main__":
    unittest.main()
