# Werkzeuge: Tests, Spieltests, Karten, gltfpack

**Stand:** 7. Dezember 2026 · ergänzt [SETUP.md](SETUP.md)

Alles läuft **gleich auf Sebastians Windows-Rechner und in der Cloud**: zu jedem Schritt gibt es ein Skript-Paar, `.ps1` für Windows und `.sh` für Linux (Cloud und CI). Muster und Erfahrungen stammen aus Two behind the wheel (`docs/WERKZEUGE.md` dort).

| Werkzeug | Wofür | Windows | Linux / Cloud | CI |
| :--- | :--- | :--- | :--- | :--- |
| **xUnit** (`tests/`) | Kern-Logik ohne Godot | `tools\test.ps1 core` | `bash tools/test.sh core` | Job „Core-Tests“ mit Abdeckung |
| **gdUnit4Net** (API 5.0.0, Adapter 3.0.0) | Godot-Tests in C# (`game/test/`) | `tools\test.ps1 godot` | `bash tools/test.sh godot` | Schritt „Godot-Tests“ |
| **Spieltests** (`game/src/Testing/`) | Headless-Läufe mit OK-Zeile, auch gegen den Export | `tools\spieltests.ps1` | `bash tools/spieltests.sh` | Schritt „Spieltests“ |
| **Kartenlinter** (`core/Cards/DeckValidator.cs`) | Kartendaten prüfen: IDs, Längen, 3 Stichworte, Tags, Ausschlüsse, Sperrliste, Typografie | mit `tools\test.ps1 core` | mit `bash tools/test.sh core` | Teil der Core-Tests, blockiert |
| **Sprachprüfung** (`tools/karten_sprache.py`) | Klingen die Kartentexte menschlich? humanizer-de 5.28.4, Hunspell de_DE, /humanizer-Regeln | `python tools\karten_sprache.py` | `python3 tools/karten_sprache.py` | Schritt „Sprachprüfung“, nur Bericht |
| **Papier-Test** (`tools/karten_druck.py`) | Karten zum Ausdrucken, Partie austeilen | `python tools\karten_druck.py --spieler 5` | `python3 tools/karten_druck.py --spieler 5` | nicht nötig |
| **gltfpack 1.3** | Blockbench-Exporte verkleinern | `tools\install-tools.ps1`, `tools\gltfpack.ps1` | `bash tools/install-tools.sh`, `bash tools/gltfpack.sh` | nicht nötig |

## Karten

Die Karten liegen als JSON in `game/data/decks/` (Rollen, Ausreden, Geheimziele, Türsteher-Regeln, Joker) und `game/data/clubs/clubs.json`. Eine Datei pro Deck, `"deck"` nennt den Typ, Texte stehen pro Sprache (`"de"` Pflicht, `"en"` vorerst nur Warnung):

```json
{ "id": "excuse.main_dj", "text": { "de": "Ich bin der Haupt-DJ." },
  "cues": { "de": ["Mein USB-Stick liegt im Kühlschrank", "Heute läuft nur Tiefkühl-Techno", "Der Chef nennt mich DJ Frostbeule"] } }
```

- Rollen tragen `tags` (`tier`, `hut`, `brille`, `uniform`), Türsteher-Regeln `kind` (`ban`/`must`), `check` (`tags`/`group`/`queue`) und bei Tag-Regeln `matchTags`. `excludes` nennt Regeln oder Clubs, die nicht zusammenpassen.
- Der Kartenlinter läuft als xUnit-Test (`ShippedDecksTests`) und prüft die ausgelieferten Decks gegen `game/data/blocklist.txt` (Marken, fremde Figuren, Prominente). Fehler brechen die CI.
- Die Sprachprüfung meldet nur Verdacht: KI-Wörter, „nicht X, sondern Y“, Gedankenstriche, mehr als eine Abtönungspartikel, Register (Karten duzen), Unicode, Rechtschreibung. Neue Wörter, die Hunspell nicht kennt, in `tools/karten_woerter.txt` eintragen. Vorher einmal `tools/install-tools` (lädt humanizer-de) und Hunspell mit deutschem Wörterbuch installieren (Linux: `apt install hunspell hunspell-de-de`; Windows: Hunspell fehlt meist, dann überspringt das Skript diesen Teil).
- Papier-Test: Ablauf, Timer und Punkte in [cards/PAPIERTEST.md](cards/PAPIERTEST.md). Ausgaben landen in `build/papiertest/` (nicht im Repo).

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
