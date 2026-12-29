# Werkzeuge: Tests, Spieltests, Karten, gltfpack

**Stand:** 29. Dezember 2026 · ergänzt [SETUP.md](SETUP.md)

Alles läuft **gleich auf Sebastians Windows-Rechner und in der Cloud**: zu jedem Schritt gibt es ein Skript-Paar, `.ps1` für Windows und `.sh` für Linux (Cloud und CI). Muster und Erfahrungen stammen aus Two behind the wheel (`docs/WERKZEUGE.md` dort).

| Werkzeug | Wofür | Windows | Linux / Cloud | CI |
| :--- | :--- | :--- | :--- | :--- |
| **xUnit** (`tests/`) | Kern-Logik ohne Godot | `tools\test.ps1 core` | `bash tools/test.sh core` | Job „Core-Tests“ mit Abdeckung |
| **gdUnit4Net** (API 5.0.0, Adapter 3.0.0) | Godot-Tests in C# (`game/test/`) | `tools\test.ps1 godot` | `bash tools/test.sh godot` | Schritt „Godot-Tests“ |
| **Spieltests** (`game/src/Testing/`) | Headless-Läufe mit OK-Zeile, auch gegen den Export: `smoke`, `netz`, `chaos`, `ui`, `leistung`, auf Wunsch `bewegung` und `steam` | `tools\spieltests.ps1` | `bash tools/spieltests.sh` | Schritt „Spieltests“ |
| **Karten-Linter** (`tools/karten_linter.py`) | Aufbau, IDs, Längen, 3 Stichworte, Tags, Clubs, Sperrliste, Stilmuster | `py -3 tools\karten_linter.py` | `python3 tools/karten_linter.py` | erster Schritt im Job „Core-Tests“, blockiert |
| **Sprachprüfung** (`tools/karten_sprache.py`) | Klingen die Kartentexte menschlich? humanizer-de 5.28.4, Hunspell de_DE, /humanizer-Regeln | `python tools\karten_sprache.py` | `python3 tools/karten_sprache.py` | Schritt „Sprachprüfung“, nur Bericht |
| **Papier-Test** (`tools/karten_druck.py`) | Karten zum Ausdrucken, Partie austeilen | `python tools\karten_druck.py --spieler 5` | `python3 tools/karten_druck.py --spieler 5` | nicht nötig |
| **Papierspiel** (`tools/papierspiel.py`) | Alle Karten im Pokerformat, Rückseiten, Bögen, Regelheft | `python tools\papierspiel.py` | `python3 tools/papierspiel.py --pdf` | für `--pdf` Node mit Playwright |
| **gltfpack 1.3** | Blockbench-Exporte verkleinern | `tools\install-tools.ps1`, `tools\gltfpack.ps1` | `bash tools/install-tools.sh`, `bash tools/gltfpack.sh` | nicht nötig |
| **Gitleaks 8.30.1** (`tools/ci/gitleaks.sh`) | Schlüssel und Passwörter in der ganzen Historie finden | – | `bash tools/ci/gitleaks.sh` | Job „Gitleaks“, blockiert |

## Karten

Format und Felder: [cards/FORMAT.md](cards/FORMAT.md), Schreibregeln: [cards/SCHREIBEN.md](cards/SCHREIBEN.md).

- Der Karten-Linter bricht bei Fehlern den Build ab. Danach prüft `tools/karten_sprache.py` die deutschen Texte noch einmal mit humanizer-de, Hunspell und den Regeln des /humanizer-Skills und meldet nur Verdacht (KI-Wörter, „nicht X, sondern Y“, Gedankenstriche, mehr als eine Abtönungspartikel, Register, Unicode, Rechtschreibung). Neue Wörter, die Hunspell nicht kennt, in `tools/karten_woerter.txt` eintragen.
- Vorher einmal `tools/install-tools` (lädt humanizer-de) und Hunspell mit deutschem Wörterbuch installieren (Linux: `apt install hunspell hunspell-de-de`; unter Windows fehlt Hunspell meist, dann überspringt das Skript diesen Teil).
- Papier-Test: Ablauf, Timer und Punkte in [cards/PAPIERTEST.md](cards/PAPIERTEST.md). `tools/karten_druck.py` schreibt Druckkarten und ausgeteilte Partien nach `build/papiertest/` (nicht im Repo).
- Papierspiel für den Tisch ohne Spielleitung: Regeln und Kartengröße in [cards/PAPIERSPIEL.md](cards/PAPIERSPIEL.md), `tools/papierspiel.py` schreibt alles nach `build/papierspiel/`.

## Spieltests

Ein Spieltest ist eine Klasse in `game/src/Testing/`, die über `TestScripts` per Kommandozeile startet und mit einer festen Zeile endet (`SMOKE-TEST OK` bzw. `… FEHLER`, Exit-Code 0/1).

| Test | Was er prüft |
| :--- | :--- |
| `smoke` | Kern, PS1-Shader, Texte DE/EN, 60 Bilder |
| `netz` | ganze Partie über ENet mit 3 und 8 Spielern |
| `chaos` | Unsinnsbefehle, Müllpakete, Abbrüche und Rückkehr; einmal mit sauberer Leitung, einmal mit 80 ms Verzögerung und 60 ms Schwankung. Dazu doppelte Punkte, Belohnung nach Wiedereintritt und eingefrorene Gäste |
| `ui` | ganze Partie nur über Knöpfe. Zeilen mit `TEXT` im Log nennen Texte, die abgeschnitten sind oder aus dem Bild ragen (Meldung, kein Fehlschlag) |
| `leistung` | läuft die Messung? Headless gibt es keine Werte der Grafikkarte |
| `bewegung` | Liste rutschender, starrer, schwebender und zitternder Figuren (Meldung, kein Fehlschlag) |
| `steam` | Lobby anlegen und verlassen, braucht den Steam-Client |

**Leistung messen** (mit Fenster, ohne andere Last): `python tools/leistung.py --faelle plaedoyer,urteil,ehrung --schalter "--players=8 --seed=2"`. Mit `--effekte alle` kommt dazu, was einzelne Effekte kosten, mit `--godot-schalter "--gpu-index 1"` misst eine andere Grafikkarte. `--grafik=sparsam` in `--schalter` misst die sparsame Stufe. **Bild einer Szene:** `godot --path game -- --spieltest=bild --fall=plaedoyer --bild=C:/pfad/bild.png --players=8 --seed=3`. Ergebnisse und Urteil je Werkzeug: [review/WERKZEUGE-SPIELE-BASIS.md](review/WERKZEUGE-SPIELE-BASIS.md).

```bash
godot --headless --path game -- --smoke-test
bash tools/spieltests.sh --exe build/linux/KommstHierNichtRein.x86_64
```

Ein Build mit `-p:Testskripte=false` enthält die Testskripte nicht (für Steam-Builds).

## gltfpack: Blockbench-Export → Godot

```bash
bash tools/gltfpack.sh  <eingabe.glb|ordner> <ausgabe.glb|ordner> [Optionen]     # Linux/Cloud
tools\gltfpack.ps1      <eingabe.glb|ordner> <ausgabe.glb|ordner> [Optionen]     # Windows
```

Die Skripte setzen immer `-noq` und verweigern `-c/-cc/-cz`; beides kann Godot 4.7.2 nicht importieren (geprüft in Two). Ablauf: Blockbench-Export unverändert nach `art/blockbench/*_roh.glb`, mit gltfpack nach `game/assets/models/`, Zeile in [ASSETS.md](ASSETS.md) eintragen, Kopie der `.bbmodel` nach `Spiele-Basis\assets\you-are-not-allowed\quelle\`.

**Figuren und Requisiten (1.6, 07.12.2026):** Format „Generic Model“, 16 Einheiten = 1 m, Boden bei y = 0, Blick nach +Z (zur Straße). Je Material eine einfarbige 16-px-Textur. Sockets sind leere Gruppen (`hat_socket`, `glasses_socket`, `hand_socket`, `jaw_pivot` mit Drehpunkt hinten am Kiefer); Würfel, die die Spielerfarbe bekommen, heißen `kleidung_*`. Export per MCP mit `export_model`, `codec_id: gltf`, Optionen `encoding: binary`, `scale: 16`, `embed_textures: true`. Figuren mit `-kn` (benannte Knoten behalten), damit Sockets, `jaw_pivot` und die `kleidung_*`-Namen erhalten bleiben; Tür und Hüte ohne, dort verschmilzt gltfpack die Würfel je Material:

```powershell
tools\gltfpack.ps1 art\blockbench\gast_grundkoerper_roh.glb game\assets\models\gast_grundkoerper.glb -kn
tools\gltfpack.ps1 art\blockbench\stahltuer_roh.glb game\assets\models\stahltuer.glb
```

Danach `godot --headless --path game --import`; die erzeugten `*_N.png` gehören mit ins Repo. Im Spiel lädt `Ps1Model.Load` (`game/src/World/Ps1Model.cs`) die Datei mit PS1-Material.
