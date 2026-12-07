# Werkzeuge: Tests, Spieltests, gltfpack

**Stand:** 7. Dezember 2026 · ergänzt [SETUP.md](SETUP.md)

Alles läuft **gleich auf Sebastians Windows-Rechner und in der Cloud**: zu jedem Schritt gibt es ein Skript-Paar, `.ps1` für Windows und `.sh` für Linux (Cloud und CI). Muster und Erfahrungen stammen aus Two behind the wheel (`docs/WERKZEUGE.md` dort).

| Werkzeug | Wofür | Windows | Linux / Cloud | CI |
| :--- | :--- | :--- | :--- | :--- |
| **xUnit** (`tests/`) | Kern-Logik ohne Godot | `tools\test.ps1 core` | `bash tools/test.sh core` | Job „Core-Tests“ mit Abdeckung |
| **gdUnit4Net** (API 5.0.0, Adapter 3.0.0) | Godot-Tests in C# (`game/test/`) | `tools\test.ps1 godot` | `bash tools/test.sh godot` | Schritt „Godot-Tests“ |
| **Spieltests** (`game/src/Testing/`) | Headless-Läufe mit OK-Zeile, auch gegen den Export | `tools\spieltests.ps1` | `bash tools/spieltests.sh` | Schritt „Spieltests“ |
| **gltfpack 1.3** | Blockbench-Exporte verkleinern | `tools\install-tools.ps1`, `tools\gltfpack.ps1` | `bash tools/install-tools.sh`, `bash tools/gltfpack.sh` | nicht nötig |

## Spieltests

Ein Spieltest ist eine Klasse in `game/src/Testing/`, die über `TestScripts` per Kommandozeile startet und mit einer festen Zeile endet (`SMOKE-TEST OK` bzw. `… FEHLER`, Exit-Code 0/1). Bisher: `--smoke-test` (Kern, PS1-Shader, Texte DE/EN, 60 Bilder). Geplant: Lobby-Test mit mehreren ENet-Clients und der Chaos-Bot (`--test-lobby`, Umsetzungsplan 1.18 und 3.7).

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
