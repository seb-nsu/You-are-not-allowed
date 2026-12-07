# Kommst hier nicht rein (You Are Not Allowed): Hinweise für Claude

Online-Partyspiel für 3 bis 8 Spieler mit Steam-Voice (Godot 4.7.2 mit C#, Jolt-Physik, Steam-P2P ohne eigene Server). Sebastian schreibt Deutsch; Doku, Commits und Spieltexte sind Deutsch (Spieltexte zusätzlich Englisch in `game/locale/texts.csv`). Ordnernamen sind Englisch.

## Wo was steht

- `docs/konzept.md`: Gesamtstand des Designs. **Abschnitt 17 sind offene Entscheidungen (E-01 bis E-16)** mit Empfehlung als Arbeitsannahme; Entscheidungen dort nachtragen. Vor Vorschlägen prüfen, ob etwas schon festgelegt ist.
- `docs/UMSETZUNGSPLAN.md`: Phasen, Aufgaben mit Nummern, wer macht was (C/S/E), Werkzeuge und Zugänge.
- `docs/PROTOTYP.md`: Stand des digitalen Prototyps und Arbeitsannahmen zu Regeln, die das Konzept offenlässt.
- `docs/ASSETS.md`: Herkunft jedes Assets, vor dem Einbinden eintragen.
- `docs/cards/FORMAT.md` (Kartenformat) und `docs/cards/SCHREIBEN.md` (Schreibregeln, Sprachprüfung mit humanizer-de und `/humanizer`). Kartenänderungen immer durch `python3 tools/karten_linter.py`.
- Code: `core/` ist enginefrei (Partie, Runde, Karten, Punkte, Netz) und mit xUnit getestet, `game/src/` verbindet es mit Godot. Hauptszene ist `game/scenes/Game.tscn`. Kartendaten als JSON in `game/data/decks/`, Clubs in `game/data/clubs/`.

## Bauen und testen

```bash
dotnet test tests/KommstHierNichtRein.Core.Tests
dotnet build game/KommstHierNichtRein.sln -warnaserror
bash tools/test.sh              # Core + Godot-Tests (gdUnit4Net, game/test/); "komplett" auch die Spieltests
bash tools/spieltests.sh        # Headless-Spieltests (Windows: tools\spieltests.ps1), gegen einen Export mit --exe
```

Godot laut `.godot-version`, unter Windows in `E:\Claude\Spiele-Basis\werkzeuge\godot\`, in der Cloud über `tools/setup-cloud.sh`. Bei frischem Klon vorher einmal `godot --headless --path game --import` und `dotnet build game/KommstHierNichtRein.sln`. Testskripte liegen in `game/src/Testing/` und werden über `TestScripts` per Kommandozeile gestartet (z. B. `-- --smoke-test`).

## Arbeitsweise

- Zeilenenden LF (`.gitattributes`), Dateien UTF-8, PowerShell-Skripte mit BOM und CRLF.
- Neue Ordner englisch benennen, Aufbau wie in Two behind the wheel und der Vorlage der Spiele-Basis halten.
- Neue Spieltexte in `game/locale/texts.csv` (DE und EN), nicht fest im Code.
- Kartentexte nach jeder Änderung mit `python3 tools/karten_sprache.py` prüfen (Regeln des /humanizer-Skills, humanizer-de, Hunspell). Karten duzen, keine Gedankenstriche, deutsche Anführungszeichen „…“, keine echten Marken, Figuren oder Personen (`tools/karten_sperrliste.txt`). Format: `docs/cards/FORMAT.md`, Werkzeuge: `docs/WERKZEUGE.md`.
- Kern-Logik mit xUnit-Tests absichern; die CI verlangt mindestens 85 % Abdeckung des Kerns.
- Ins Repo kommt nur, was das Spiel lädt. Arbeitsdateien (Kopien der `.bbmodel`, `.aseprite`, Referenzen) liegen in `E:\Claude\Spiele-Basis\assets\you-are-not-allowed\` (`quelle\`, `generiert\`, `referenzen\`).
- Die Spiele-Basis ist kein Git-Repo; zentrale Werkzeug-Dateien dort nicht ändern, ohne Sebastian zu fragen.
- Branch und Pull Request für Änderungen, nicht direkt auf `main`.
