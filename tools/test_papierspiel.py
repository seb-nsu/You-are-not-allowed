"""Tests für tools/papierspiel.py: python3 -m unittest discover -s tools -p "test_*.py"."""
from __future__ import annotations

import shutil
import sys
import tempfile
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import papierspiel as ps  # noqa: E402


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


if __name__ == "__main__":
    unittest.main()
