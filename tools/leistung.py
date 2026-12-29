#!/usr/bin/env python3
"""Kopie von pruefen/leistung.py und Teilen von spieltests.py aus der Spiele-Basis, Stand 29.12.2026.
Ergänzt: --schalter und --godot-schalter.

Leistungsmessung über mehrere Fälle (Level, Biome, Gegnerzahlen) mit einer Vergleichstabelle.

    python leistung.py --projekt PFAD --faelle strand,hafen,vulkan [--sekunden 20] [--csv leistung.csv]
    python leistung.py --projekt PFAD --faelle strand --vergleich alt.csv
    python leistung.py --projekt PFAD --faelle strand --effekte alle        # oder ssao,glow,schatten

Startet je Fall das Spiel mit Fenster und „-- --spieltest=leistung --fall=… --csv=… --sekunden=…“ (Baustein
game/src/Testing/Leistungsmessung.cs). Das Spiel stellt den Fall selbst her. Headless wird nichts gezeichnet, darum immer mit
Fenster und ohne VSync. Es zählt die Messung auf dem Zielrechner; Software-Grafik (Cloud, CI) taugt nur für Zahlen
wie Zeichenaufrufe und für Vergleiche auf derselben Maschine.

gpu_ms ist die Zeit der Grafikkarte für ein Bild, zeichnen_cpu_ms die Vorbereitung auf der CPU. Liegt gpu_ms nahe an
bild_ms, bremst die Grafikkarte, sonst Spiellogik oder Zeichenaufrufe.

--effekte misst jeden Fall danach je Effekt noch einmal ohne ihn und zeigt, wie viel Zeit der Grafikkarte er kostet.
Die Namen stehen in Leistungsmessung.EffektNamen, dazu kommen eigene des Spiels. Zum Schluss läuft der Fall noch einmal
mit allem: Der Abstand zum ersten Durchgang ist die Schwankung, kleinere Ersparnisse sagen nichts. Einzelne Kosten
lassen sich nicht einfach zusammenzählen (ein Projektor etwa braucht den Schatten seines Lichts).

--vergleich hält eine frühere Tabelle daneben und meldet jeden Wert, der um mehr als --grenze Prozent gestiegen ist
(bei Spalten mit „fps“ im Namen: gefallen ist). Dann ist der Exit-Code 1.
"""
from __future__ import annotations

import argparse
import csv
import os
import re
import shlex
import shutil
import subprocess
import sys
from datetime import datetime
from pathlib import Path

FEHLERZEILE = re.compile(r"SCRIPT ERROR|Unhandled exception|System\.\w*Exception:")


def godot_finden(angabe: str | None) -> str:
    for kandidat in (angabe, os.environ.get("SPIEL_GODOT"), os.environ.get("GODOT_BIN"), "godot"):
        if kandidat and (gefunden := shutil.which(kandidat)):
            return gefunden
    sys.exit("Godot nicht gefunden: --godot angeben oder SPIEL_GODOT setzen")


def starten(godot: str, projekt: Path, schalter: list[str], fenster: bool, zeit: float,
            godot_schalter: tuple[str, ...] = ()) -> tuple[int | None, str]:
    """(Exit-Code oder None bei Zeitüberschreitung, Ausgabe)."""
    befehl = [godot, "--path", str(projekt), *godot_schalter]
    if not fenster:
        befehl.insert(1, "--headless")
    elif sys.platform.startswith("linux") and not os.environ.get("DISPLAY"):
        if not shutil.which("xvfb-run"):
            sys.exit("Kein Bildschirm und kein xvfb-run: Tests mit Bild gehen hier nicht")
        befehl = ["xvfb-run", "-a", "-s", "-screen 0 1920x1080x24", *befehl, "--rendering-driver", "opengl3"]
    # Eigene Prozessgruppe, damit beim Abbruch auch Godot hinter xvfb-run endet
    p = subprocess.Popen(befehl + ["--", *schalter], stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                         text=True, encoding="utf-8", errors="replace", start_new_session=os.name != "nt")
    try:
        aus, _ = p.communicate(timeout=zeit)
        return p.returncode, aus
    except subprocess.TimeoutExpired:
        if os.name == "nt":
            p.kill()
        else:
            import signal
            os.killpg(p.pid, signal.SIGKILL)
        aus, _ = p.communicate()
        return None, aus or ""


def urteil(name: str, code: int | None, aus: str) -> str:
    """Leerer Text = bestanden, sonst der Grund."""
    if code is None:
        return "Zeitüberschreitung"
    zeile = next((z for z in aus.splitlines() if z.startswith(f"SPIELTEST {name} ")), "")
    if "FEHLER" in zeile:
        return zeile.split("FEHLER", 1)[1].lstrip(": ") or "Fehler ohne Text"
    if not zeile.startswith(f"SPIELTEST {name} OK"):
        return f"keine Ergebniszeile (Exit-Code {code})"
    if code != 0:
        return f"Exit-Code {code}"
    if treffer := next((z for z in aus.splitlines() if FEHLERZEILE.search(z)), None):
        return treffer.strip()
    return ""


def lesen(pfad: Path) -> tuple[list[str], list[dict[str, str]]]:
    with pfad.open(encoding="utf-8-sig", newline="") as f:
        kopf = f.readline()
        f.seek(0)
        leser = csv.DictReader(f, delimiter=";" if ";" in kopf else ",")
        zeilen = list(leser)
        return list(leser.fieldnames or []), zeilen


def zahl(text: str | None) -> float | None:
    try:
        return float((text or "").replace(",", "."))
    except ValueError:
        return None


def effekte_zeigen(zeilen: list[dict[str, str]]) -> None:
    """Je Fall, was die Grafikkarte ohne den Effekt spart."""
    gpu = {z["fall"]: zahl(z.get("gpu_ms")) for z in zeilen}
    for fall in [f for f in gpu if f"{f}-ende" in gpu]:
        basis, ende = gpu[fall], gpu[f"{fall}-ende"]
        if not basis or ende is None:
            print(f"{fall}: keine Zeit der Grafikkarte gemessen")
            continue
        schwankung = abs(ende - basis)
        print(f"{fall}: Grafikkarte {basis:.3f} ms, Schwankung {schwankung:.3f} ms")
        anfang = f"{fall}-ohne-"
        ersparnis = {f[len(anfang):]: (basis + ende) / 2 - w for f, w in gpu.items() if f.startswith(anfang) and w is not None}
        for name, ms in sorted(ersparnis.items(), key=lambda e: -e[1]):
            hinweis = "" if abs(ms) > schwankung else "  (innerhalb der Schwankung)"
            print(f"  {name:14} {ms:7.3f} ms  {ms / basis * 100:5.1f} %{hinweis}")


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--projekt", type=Path, default=Path("game"))
    ap.add_argument("--godot")
    ap.add_argument("--faelle", required=True, help="Namen, mit Komma getrennt")
    ap.add_argument("--sekunden", type=float, default=20)
    ap.add_argument("--effekte", help="alle oder Namen mit Komma: je Effekt ein Durchgang ohne ihn")
    ap.add_argument("--csv", type=Path, default=Path(f"leistung-{datetime.now():%Y-%m-%d_%H%M}.csv"))
    ap.add_argument("--vergleich", type=Path)
    ap.add_argument("--grenze", type=float, default=10, help="erlaubte Verschlechterung in Prozent")
    ap.add_argument("--schalter", default="", help='eigene Schalter für das Spiel, z. B. "--players=8 --seed=3"')
    ap.add_argument("--godot-schalter", default="", help='Schalter für Godot, z. B. "--gpu-index 1 --resolution 1280x720"')
    a = ap.parse_args()
    if a.csv.exists():
        sys.exit(f"{a.csv} gibt es schon, bitte anderen Namen wählen")
    godot = godot_finden(a.godot)
    fehler = 0
    for fall in a.faelle.split(","):
        schalter = ["--spieltest=leistung", f"--fall={fall}", f"--csv={a.csv.resolve()}", f"--sekunden={a.sekunden:g}", *shlex.split(a.schalter)]
        zeit = a.sekunden + 120
        if a.effekte:
            schalter.append(f"--effekte={a.effekte}")
            # höchstens 13 eingebaute und einige eigene Effekte, dazu Anfang, Ende und je Durchgang 2 s Anlauf
            durchgaenge = 20 if "alle" in a.effekte.split(",") else len(a.effekte.split(",")) + 2
            zeit = (a.sekunden + 2) * durchgaenge + 120
        code, aus = starten(godot, a.projekt, schalter, True, zeit, ("--disable-vsync", *shlex.split(a.godot_schalter)))
        grund = urteil("leistung", code, aus)
        print(f"{'FEHLER' if grund else 'ok    '} {fall}  {grund}", flush=True)
        fehler += bool(grund)
    if not a.csv.exists():
        return 1
    kopf, zeilen = lesen(a.csv)
    breite = {k: max(len(k), *(len(z[k] or "") for z in zeilen)) for k in kopf}
    for z in [dict(zip(kopf, kopf)), *zeilen]:
        print("  ".join((z[k] or "").rjust(breite[k]) for k in kopf))
    if a.effekte:
        effekte_zeigen(zeilen)
    print(f"Tabelle: {a.csv}")
    if a.vergleich:
        _, alt = lesen(a.vergleich)
        schluessel = next((k for k in kopf if k.lower() == "fall"), kopf[0])
        frueher = {z[schluessel]: z for z in alt}
        schlechter = 0
        for z in zeilen:
            for k in kopf:
                neu, war = zahl(z[k]), zahl(frueher.get(z[schluessel], {}).get(k))
                if k == schluessel or neu is None or not war:
                    continue
                p = (neu / war - 1) * 100 * (-1 if "fps" in k.lower() else 1)
                if p > a.grenze:
                    schlechter += 1
                    print(f"SCHLECHTER {z[schluessel]} {k}: {war:g} auf {neu:g}")
        if not schlechter:
            print(f"Kein Wert um mehr als {a.grenze:g} % schlechter als in {a.vergleich}")
        fehler += schlechter
    return 1 if fehler else 0


if __name__ == "__main__":
    sys.exit(main())
