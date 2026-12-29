# Einrichtung (Phase 0)

**Stand:** 7. Dezember 2026 · gehört zu [UMSETZUNGSPLAN.md](UMSETZUNGSPLAN.md), Phase 0 · Aufbau nach `projekte/_vorlage-dotnet` der Spiele-Basis und Two behind the wheel

## Projektaufbau

| Pfad | Inhalt |
| :--- | :--- |
| `game/` | Godot-Projekt (`project.godot`, `KommstHierNichtRein.csproj`, `.sln`, Szenen, C#-Skripte, Daten, Shader, Texte) |
| `game/src/` | C# mit Godot: `Boot/` (Hauptszene), `Net/`, `Voice/`, `Audio/`, `Avatars/`, `Door/`, `UI/`, `World/`, `Testing/` (Headless-Tests) |
| `game/data/` | `decks/` (Karten als JSON), `clubs/` |
| `game/assets/` | `models/` (gltfpack-Ausgaben), `textures/`, `sfx/`; Musik in `game/audio/music/` |
| `game/test/` | Godot-Tests in C# (gdUnit4Net) |
| `core/` | Spiel-Logik ohne Godot: `Match/`, `Round/`, `Cards/`, `Rules/`, `Scoring/`, `Queue/`, `Clubs/`, `Net/`, `Events/` |
| `tests/` | xUnit-Tests für `core/` |
| `tools/` | Skripte (`setup-cloud.sh`, `test.*`, `spieltests.*`, `install-tools.*`, `gltfpack.*`, `godot-finden.*`), `ci/`, `blockbench/` |
| `art/blockbench/` | `.bbmodel` und Roh-Exporte (`*_roh.glb`) |
| `docs/` | Konzept, Umsetzungsplan, diese Datei; `art/`, `cards/`, `playtests/`, `review/` |
| `.github/workflows/ci.yml` | CI: Gitleaks, Tests, Godot-Build, Spieltests, Export Windows/Linux |
| `.github/dependabot.yml` | monatliche Update-PRs für Actions und NuGet |

Leere Ordner halten eine `.gitkeep`, bis der erste Inhalt kommt; dann kann sie weg.

**Versionen:** Godot **4.7.2 .NET**, .NET **8**. Die Godot-Version steht in `.godot-version` (`4.7.2-stable-mono`, Schreibweise wie die Ordner in `Spiele-Basis\werkzeuge\godot\`). CI, `tools/setup-cloud.sh` und die Testskripte lesen sie von dort. Bei einem Wechsel zusätzlich `game/KommstHierNichtRein.csproj` (`Godot.NET.Sdk/4.7.2`) anpassen.

## Lokal unter Windows (Sebastian)

Das Projekt liegt unter `E:\Claude\Spiele-Basis\projekte\you-are-not-allowed\`, Arbeitsdateien unter `E:\Claude\Spiele-Basis\assets\you-are-not-allowed\` (`quelle\`, `generiert\`, `referenzen\`). Godot, gltfpack, Addons und MCP-Server liegen zentral unter `E:\Claude\Spiele-Basis\werkzeuge\`.

1. **Godot .NET** liegt unter `E:\Claude\Spiele-Basis\werkzeuge\godot\4.7.2-stable-mono\`. `tools\test.ps1` findet es dort; liegt die Spiele-Basis woanders, `SPIELE_BASIS` setzen.
2. **.NET 8 SDK** (`winget install Microsoft.DotNet.SDK.8`), falls `dotnet --list-sdks` keine 8.x zeigt.
3. **Git LFS:** `git lfs install` (einmal pro Rechner). LFS gilt nur für Musik, Sprache, Videos und schwere Quellformate; `.glb` und `.png` liegen normal im Repo.
4. Godot starten → Importieren → `...\you-are-not-allowed\game\project.godot`, einmal **Build**, dann **F5**. In der Konsole steht `Kommst hier nicht rein startet. Godot 4.7.2 …`.
5. Tests: `powershell -ExecutionPolicy Bypass -File tools\test.ps1`, Spieltests: `tools\spieltests.ps1`.

**Addons:** godot-ai 4.5.3 (seit 09.12.2026, direkt aus `werkzeuge\godot-addons\godot-ai-4.5.3\`), GdUnit4 6.2.3 und Aseprite Wizard 9.8.0 liegen in `game/addons/`, ursprünglich kopiert aus `projekte/_vorlage-dotnet/addons/` (gleiche Versionen wie in `werkzeuge\godot-addons\`). Nach einem Update der globalen godot-ai-Fassung das Addon hier ersetzen, die Versionen müssen gleich sein. Im Export sind alle drei ausgeschlossen (`export_presets.cfg`).

**Wichtig bei frischem Klon:** vor dem Smoke-Test einmal `dotnet build game/KommstHierNichtRein.sln` (oder im Editor „Build“). Ohne gebaute C#-Assembly läuft kein Testskript.

## Cloud-Umgebung (Claude Code)

`tools/setup-cloud.sh` installiert .NET 8 (Ubuntu-Paket) und Godot .NET in der Version aus `.godot-version` nach `/opt` (Link `/usr/local/bin/godot`). Mit `WITH_TEMPLATES=1` zusätzlich die Export-Vorlagen (rund 1,2 GB).

**Damit es bei jeder neuen Sitzung automatisch passiert:** in den Einstellungen der Claude-Code-Umgebung als Setup-Skript eintragen: `bash tools/setup-cloud.sh`. Netzwerkfreigaben: Ubuntu-Paketquellen, `github.com` und `objects.githubusercontent.com` (Godot, Steamworks.NET), `api.nuget.org`.

## CI (GitHub Actions)

- **Bei jedem Pull Request:** Kern-Tests mit Abdeckung (mindestens 85 %), Godot-Import, C#-Build mit Warnungen als Fehler, Godot-Tests (gdUnit4Net), Headless-Spieltests.
- **Bei Push auf `main` und manuell** (Actions → CI → Run workflow): zusätzlich Export für Windows und Linux, Spieltests gegen den Linux-Export, Upload als Artefakt (5 Tage).
- **Montags und manuell:** Windows-Export mit Spieltests gegen die EXE.
- **Bei jedem Lauf:** Gitleaks sucht in der ganzen Historie nach Schlüsseln (`tools/ci/gitleaks.sh`) und meldet nur Datei und Commit. Bei einem Fund den Schlüssel sperren und tauschen, die Historie nicht umschreiben.

Alle Actions stehen auf einem festen Commit, die Version steht als Kommentar dahinter. Dependabot (`.github/dependabot.yml`) schlägt einmal im Monat neue Versionen vor, höchstens je einen PR für Actions und NuGet.

## Steam

Steamworks.NET.AnyCPU 2026.165.2 (MIT, Steamworks SDK 1.65, Entscheidung E-13) kommt per NuGet, samt den nativen `steam_api`-Bibliotheken; der Build kopiert sie nach `game/native/` (nicht eingecheckt). Der Steam-Client muss aktuell sein, sonst meldet das Spiel „Steam-Client zu alt“. Für Tests ohne eigene App-ID gilt die Test-App-ID 480 in einer lokalen `steam_appid.txt` (per `.gitignore` ausgeschlossen).

## Werkzeuge auf Sebastians Rechner

Programme und MCP-Server sind global eingerichtet (Spiele-Basis: `werkzeuge\programme.md`, `werkzeuge\mcp\mcp.md`). Dieses Repo trägt keine eigenen MCP-Einträge. Die lokalen MCP-Server (godot-ai, Blockbench, Aseprite) erreicht Claude nur, wenn es auf dem Rechner selbst läuft, z. B. als Remote-Control-Sitzung im Projektordner.
