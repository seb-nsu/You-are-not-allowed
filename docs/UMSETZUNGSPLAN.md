# Kommst hier nicht rein (You Are Not Allowed) – Umsetzungsplan

**Stand:** 10. Dezember 2026 · **Version:** 1.1 · **Grundlage:** [konzept.md](konzept.md) v1.1 vom 10.12.2026 (Entscheidungen E-01 bis E-16 in Abschnitt 17, seit 10.12.2026 alle getroffen)

Dieser Plan beschreibt den Weg vom leeren Repo `seb-nsu/You-are-not-allowed` bis zum Steam-Start. Aufbau, Ordnerstruktur und Konventionen folgen der **Spiele-Basis** (`E:\Claude\Spiele-Basis`): der C#-Vorlage `projekte/_vorlage-dotnet` und dem Schwesterprojekt **Two behind the wheel**, das denselben Tech-Stack (Godot 4.7.2 .NET, Steamworks.NET, PS1-Look, Blockbench) schon produktiv nutzt. Wie dort gilt: **keine Festtermine**, die Phasen stehen in der Reihenfolge ihrer Abhängigkeiten, Dauern sind Arbeitsschätzungen.

---

## Inhalt

1. [Legende: Wer macht was?](#1-legende-wer-macht-was)
2. [Welche Werkzeuge braucht Claude dafür?](#2-welche-werkzeuge-braucht-claude-dafür)
3. [Was aus der Spiele-Basis übernommen wird](#3-was-aus-der-spiele-basis-übernommen-wird)
4. [Projektstruktur im Repo](#4-projektstruktur-im-repo)
5. [Reihenfolge auf einen Blick](#5-reihenfolge-auf-einen-blick)
6. [Phase 0: Einrichtung](#6-phase-0-einrichtung)
7. [Phase 0P: Papier-/Discord-Test](#7-phase-0p-papier-discord-test)
8. [Phase 1: Digitaler Prototyp (3 Wochen)](#8-phase-1-digitaler-prototyp-3-wochen)
9. [Phase 2: Clip-Test (1 Woche)](#9-phase-2-clip-test-1-woche)
10. [Phase 3: Vertical Slice (4 Wochen)](#10-phase-3-vertical-slice-4-wochen)
11. [Phase 4: Steam Playtest (3 Wochen)](#11-phase-4-steam-playtest-3-wochen)
12. [Phase 5: Start-Inhalt (4 Wochen)](#12-phase-5-start-inhalt-4-wochen)
13. [Phase 6: Start und Betrieb](#13-phase-6-start-und-betrieb)
14. [Externe Systeme und Konten](#14-externe-systeme-und-konten)
15. [Was Sebastian selbst tun muss](#15-was-sebastian-selbst-tun-muss)
16. [Offene Entscheidungen und ihr spätester Zeitpunkt](#16-offene-entscheidungen-und-ihr-spätester-zeitpunkt)
17. [Arbeitsweise mit Claude Code](#17-arbeitsweise-mit-claude-code)
18. [Risiken für den Plan](#18-risiken-für-den-plan)

---

## 1. Legende: Wer macht was?

| Kürzel | Bedeutung | Beispiele |
| :--- | :--- | :--- |
| **C** | **Claude Code macht es selbst im Repo.** Code, Szenen, Kartendaten als Entwurf, Shader, Skripte, Tests, CI, Doku. Ergebnis kommt als Pull Request. | Runden-State-Machine, Voice-Pipeline, Karten-Linter |
| **S** | **Braucht Sebastians Hände oder Entscheidung.** Spielgefühl, finale Kartentexte, Pixel-Art und Modell-Feinschliff, Geld, Konten, Freigaben, Review und Merge. | Papier-Test leiten, Go/No-Go, E-xx entscheiden |
| **E** | **Braucht ein externes System, Werkzeug, Konto oder Menschen.** Immer mit *was genau* und *ab wann*. | Steamworks-Partnerkonto, 4–8 Testspieler, Muttersprachler |

Kombinationen wie **C + S** heißen: Claude baut, Sebastian beurteilt.

**Grundregel (wie in Two):** Claude legt keine Konten an, bezahlt nichts, unterschreibt nichts und speichert keine Zugangsdaten im Repo.

**Besonderheit dieses Spiels:** Fast jeder Test braucht **mehrere echte Menschen mit Mikrofon**. Claude kann Logik, Netz und Audio-Signalweg automatisch prüfen, aber nicht, ob Plädoyers lustig sind oder ob Sprache über Steam sauber ankommt. Die S/E-Testtermine sind deshalb der eigentliche Taktgeber des Plans.

---

## 2. Welche Werkzeuge braucht Claude dafür?

Kurzantwort auf Sebastians Frage: **Fast alles ist schon da.** Die Spiele-Basis hat Godot 4.7.2 .NET, die MCP-Server (godot-ai, Blockbench, Aseprite, Blender, Meshy, Gemini-Bild) und die Vorlage mit CI. Neu zu klären sind nur drei Dinge: das Setup-Skript in der Cloud-Umgebung, eine Remote-Control-Sitzung im neuen Projektordner und ein paar Mitspieler mit Steam-Konten.

### 2.1 Unbedingt nötig

| Werkzeug / Zugang | Wofür | Status | Was Sebastian tun muss |
| :--- | :--- | :--- | :--- |
| **Schreibzugriff auf `seb-nsu/You-are-not-allowed`** | Branches, Pull Requests | vorhanden | – |
| **Cloud-Umgebung mit Godot .NET 4.7.2 + .NET 8** | Bauen, xUnit-Tests, headless Spieltests, Chaos-Bot | Skript `tools/setup-cloud.sh` liegt in der Vorlage fertig | Setup-Skript in den Einstellungen der Claude-Code-Umgebung eintragen (`bash tools/setup-cloud.sh`); Netzwerkzugriff auf GitHub-Releases (Godot, Steamworks.NET), NuGet und Ubuntu-Paketquellen erlauben |
| **GitHub Actions** | CI: Tests, C#-Build mit `-warnaserror`, Smoke-Test, Export Windows/Linux | Workflow-Muster in der Vorlage | Actions im Repo aktiv lassen (ein Klick, falls aus) |
| **Remote Control auf dem Spiele-PC** im Ordner `E:\Claude\Spiele-Basis\projekte\you-are-not-allowed` | godot-ai (Editor steuern, Screenshots), Blockbench-MCP (Avatare, Props, Tür), Aseprite-MCP/CLI (Texturen, Stempel), Test mit echtem Steam-Client | MCP-Server laufen bereits global auf dem PC (in dieser Sitzung als „announced“ gesehen) | Sitzung freigeben, wenn Claude Modelle baut oder mit Steam testet; Blockbench bzw. Godot-Editor dafür geöffnet haben |
| **Steam-Client + mehrere Steam-Konten** | Lobby, Valve-Relay, **Steam-Voice** mit App-ID 480 („Spacewar“) | Steam auf dem PC installiert | Für Voice-Tests ab Prototyp Woche 1 mindestens 2, für die Abnahme 4–8 Konten auf getrennten Rechnern (Freunde) |

### 2.2 Später nötig

| Werkzeug | Wofür | Ab wann |
| :--- | :--- | :--- |
| **Steamworks-Partnerkonto** + eigene App-ID | Steam-Seite, Playtest, Workshop (`SteamUGC`), Timeline-API mit eigener App | jetzt beantragen, gebraucht ab Phase 3 |
| **Steam-Build-Account als GitHub-Secret** | automatischer Upload per `steamcmd` | Phase 4 |
| **FFmpeg** (LGPL-Build) | eigener 9:16-Clip-Exporter (E-08 b) | erst nach dem Start, falls E-08 so entschieden |
| **Python 3** | Karten-Linter, Kartentabellen, KI-Protokoll | Phase 0 (in Cloud und auf dem PC vorhanden) |
| **Twitch** | Publikumsliebling per Chat | Phase 5; laut Konzept 13.6 anonymer IRC-Zugang, **kein Konto und keine Twitch-App nötig** |

### 2.3 Optional, mit Vorsicht

| Werkzeug | Einsatz | Einschränkung |
| :--- | :--- | :--- |
| **Gemini-Bild** (MCP) | Moodboards, Schlüsselbild-Entwürfe, Neonschild-Ideen nach `assets/<spiel>/referenzen` | nie als finales Asset (Steam-KI-Regeln, Konzept 14) |
| **Meshy** (MCP) | Referenzen für Figuren-Proportionen | nie als Spiel-Asset, wie in Two |
| **ACE-Step** (lokal über ComfyUI) | Club-Bass, Musik je Club | KI-Musik wäre auf Steam offenzulegen; Konzept verlangt lizenzfreie Musik, Entscheidung mit E-10 zusammen treffen |
| **Fish Audio** (Connector in diesem Projekt) | Platzhalter-Stimmen der Bot-Gäste im Duell (E-09 b, Aufgabe D.4), Platzhalter-Ansagen | KI-Stimmen ebenfalls offenlegungspflichtig, wenn sie im fertigen Spiel bleiben; Empfehlung: finale Aufnahmen mit Menschen (D.20) |
| **Codex-Plugin** | zweite Meinung zu Netz- und Voice-Code | wie in Two, nur Review |

### 2.4 Nicht nötig

- **Kein eigener Server, keine Datenbank, keine KI zur Laufzeit** (Konzept 1 und 13).
- **Unity, LimboAI, Popochiu, Dialogue Manager:** passen nicht (C#-Projekt, kein Dialogsystem nötig).
- **Spracherkennung:** bewusst ausgeschlossen, Clubregeln werden per Petz-Button gemeldet.

---

## 3. Was aus der Spiele-Basis übernommen wird

| Baustein | Quelle in der Spiele-Basis | Für dieses Spiel |
| :--- | :--- | :--- |
| Projektgerüst (`project.godot` mit Jolt, `.csproj`, `.sln`, `.gitattributes` mit LFS, `.gitignore`, `.godot-version` = `4.7.2-stable-mono`) | `projekte/_vorlage-dotnet` | 1:1 kopieren, Namen anpassen (siehe 4) |
| Addons godot-ai 4.5.3 (seit 09.12.2026), GdUnit4 6.2.3, Aseprite Wizard 9.8.0 | Vorlage `addons/` | übernehmen; godot-ai muss gleiche Version wie global haben |
| `.claude/rules/` (Shader, Szenendateien, Tests) | Vorlage | übernehmen |
| CI-Workflow `ci.yml`, `tools/setup-cloud.sh` | Vorlage (Muster aus Two) | übernehmen, `SPIEL` anpassen; zusätzlich Job „Karten-Linter“ und „Chaos-Bot“ |
| **Trennung `core/` (enginefrei, xUnit) und `game/src/` (Godot)** | Two | übernehmen: Runden-Logik, Karten, Punkte, Host-Nachfolge sind reine Logik und ohne Engine testbar |
| **Steamworks.NET 2024.8.0 inkl. Laden der nativen `steam_api`** über die `.csproj` mit Prüfsumme | Two `game/ZweiAmSteuer.csproj`, `game/native/` | übernehmen; in Woche 1 prüfen, ob die neuere Paketreihe `Steamworks.NET.AnyCPU` (2026.x auf NuGet) sinnvoller ist → beantwortet E-13 |
| **Transportschicht `INetTransport`** mit Steam-, ENet- und Loopback-Umsetzung | Two `core/Net/`, `game/src/Net/` | als Muster nehmen, aber **von 2 auf bis zu 8 Peers erweitern** (Two ist Punkt-zu-Punkt); ENet ist der Test-Transport aus Konzept 13.3 |
| **PS1-Shader** (`ps1.gdshaderinc`, `ps1_lit`, `ps1_unshaded`, `ps1_post`) und `Ps1Model.Load` | Two `game/shaders/`, `game/src/World/Ps1Model.cs` | übernehmen: Konzept 11 verlangt denselben Look (Nearest, 64×64-Texturen, feste Palette) |
| Blockbench-Ablauf bis `.glb` + gltfpack (`-noq`, nie `-c`) | `werkzeuge/mcp/mcp.md`, Two `docs/WERKZEUGE.md`, `tools/gltfpack.*` | übernehmen für Avatare, Props, Tür, Türsteher |
| Headless-Spieltests über `RunScript` und `tools/spieltests.*` | Two `game/src/Testing/` | übernehmen, Grundlage für den Multiplayer-Chaos-Bot |
| Texte in `game/locale/texts.csv` (DE/EN) | Two | übernehmen für UI-Texte; **Karten** bleiben JSON mit Sprachfeld (Konzept 13.4) |
| Doku-Set: `SETUP.md`, `WERKZEUGE.md`, `PROTOTYP.md`, `ART-BIBLE.md`, `ASSETS.md`, `KI-OFFENLEGUNG.md`, `playtests/` (Ablauf, Fragebogen, Berichtsvorlage) | Two `docs/` | übernehmen und anpassen |
| KI-Protokoll | `werkzeuge/ki-protokoll/ki_protokoll.py` | `docs/ki-protokoll.csv` im Repo, Grundlage für die Steam-Offenlegung |
| Dokumentvorlagen (Art-Bible, Playtest-Bericht) | `werkzeuge/vorlagen/dokumente/` | für `ART-BIBLE.md` und Playtest-Berichte |

**Regeln der Spiele-Basis, die hier gelten:** gearbeitet wird lokal in `projekte/you-are-not-allowed`, Drive ist nur Spiegel. Ins Repo kommt nur, was das Spiel lädt; Arbeitsdateien (`.bbmodel`-Kopien, `.aseprite`, Referenzen) nach `assets/you-are-not-allowed/{quelle,generiert,referenzen}`. Namen klein, ohne Leerzeichen und Umlaute. Doku, Commits und Spieltexte auf Deutsch, Spieltexte zusätzlich Englisch.

---

## 4. Projektstruktur im Repo

**Namen (Vorschlag):** Repo-Ordner lokal `you-are-not-allowed`, Assembly und Namespace `KommstHierNichtRein`, Asset-Ordner in der Spiele-Basis `assets/you-are-not-allowed/`. Das Konzept zieht als `docs/konzept.md` ein (ersetzt die Rolle der `GDD.md` in Two; Entscheidungen stehen dort in Abschnitt 17).

```
you-are-not-allowed/
├─ .claude/rules/              shader.md, szenendateien.md, tests.md (aus der Vorlage)
├─ .github/
│  ├─ workflows/ci.yml         Core-Tests, C#-Build -warnaserror, Smoke-Test, Karten-Linter, Chaos-Bot, Export
│  └─ pull_request_template.md
├─ .gitattributes / .gitignore / .godot-version (4.7.2-stable-mono)
├─ CLAUDE.md                   Hinweise für Claude (Aufbau wie in Two)
├─ README.md                   Stand, Links auf docs/
├─ art/blockbench/             .bbmodel und Roh-Exporte (*_roh.glb): Gast-Grundkörper, Türsteher, Tür, Props
├─ core/                       KommstHierNichtRein.Core.csproj, enginefrei
│  ├─ Match/                   Partie, Türsteher-Reihenfolge, Akte (Warm-up, Peak, Afterhour), VIP
│  ├─ Round/                   5-Phasen-State-Machine, Timer, Plädoyerzeit nach Spielerzahl
│  ├─ Cards/                   Kartentypen, Deck, Ziehen, Draft (1 aus 2), Tags, Ausschluss-Prüfung
│  ├─ Rules/                   Türsteher-Auftrag (Bann + Pflicht), automatische Tag-Prüfung, „Gefeuert!“
│  ├─ Scoring/                 Punkte-Tabelle aus Konzept 5, Peak-Verdopplung, Beschwerde
│  ├─ Queue/                   Schlange, Live-Wetten, Sabotage, Joker/Chaos-Wirkungen
│  ├─ Clubs/                   Club-Definition, Sonderregel, Petz-Meldungen
│  ├─ Net/                     INetTransport (N Peers), Protokoll, GameState-Snapshot (JSON < 8 KB), Nachfolge-Liste
│  └─ Events/                  Event-Bus (Muster aus Two)
├─ game/
│  ├─ project.godot, KommstHierNichtRein.csproj/.sln, export_presets.cfg, Directory.Build.targets
│  ├─ addons/                  godot_ai, gdUnit4, AsepriteWizard
│  ├─ data/decks/              roles.json, excuses.json, secret_goals.json, bouncer_orders.json, jokers.json, tags.json (je mit de/en)
│  ├─ data/clubs/              clubs.json (Format: docs/cards/FORMAT.md)
│  ├─ scenes/                  Game.tscn (eine 3D-Hauptszene: Clubstraße), Menü, Lobby
│  ├─ src/
│  │  ├─ Boot/                 Start, Testzugang (RunScript)
│  │  ├─ Net/                  SteamTransport, EnetTransport, SteamLobby, HostMigration
│  │  ├─ Voice/                SteamVoice, PeerVoiceBus (AudioStreamGenerator je Spieler), LipSync (RMS), Schreischutz
│  │  ├─ Audio/                Club-Bass mit Tür-Low-Pass, Stimmfilter je Club, Megafon
│  │  ├─ Avatars/              Sockets head/jaw_pivot/hat_socket/glasses_socket, Kostüm-Props
│  │  ├─ Door/                 Tür, Spotlight, Stempel-Urteil in Zeitlupe
│  │  ├─ UI/                   Karten, Glücksrad, Wetten, Petz-Button, Ergebniskarte, Loc
│  │  ├─ Twitch/               anonymer IRC-Leser (!1/!2/!3)
│  │  ├─ Clips/                Steam-Timeline-Markierungen
│  │  └─ Testing/              Smoke, Lobby-Test, Chaos-Bot (--test-lobby)
│  ├─ shaders/                 PS1-Shader aus Two
│  ├─ assets/modelle|texturen|sfx, audio/music
│  ├─ locale/texts.csv         UI-Texte DE/EN
│  ├─ native/                  steam_api (wird beim Build geholt)
│  └─ test/                    gdUnit4Net-Tests mit Godot-Typen
├─ tests/KommstHierNichtRein.Core.Tests/   xUnit für core/
├─ tools/
│  ├─ setup-cloud.sh, install-tools.ps1/.sh, test.ps1/.sh, spieltests.ps1/.sh, godot-finden.*
│  ├─ gltfpack.ps1/.sh
│  ├─ karten_linter.py         Duplikate, Textlänge, Marken-/Promi-Warnung, Ausschluss-Tags (Konzept 13.7)
│  ├─ karten_tabelle.py        Lesefassung und CSV der Karten
│  ├─ karten_sprache.py        Sprachprüfung der Kartentexte (humanizer-de, Hunspell, /humanizer-Regeln)
│  ├─ karten_druck.py          Druckfassung und ausgeteilte Partie für den Papier-Test
│  ├─ papierspiel.py           Papierspiel für den Tisch: Karten 63 × 88 mm, Rückseiten, Bögen, Regelheft
│  └─ blockbench/              Skripte für Blockouts (Muster aus Two)
└─ docs/
   ├─ konzept.md               Gesamtstand (aus PR #1)
   ├─ UMSETZUNGSPLAN.md        dieser Plan
   ├─ SETUP.md, WERKZEUGE.md, PROTOTYP.md
   ├─ ART-BIBLE.md, art/       Palette (32 Neonfarben), Avatar-Maße, Socket-Namen
   ├─ ASSETS.md, KI-OFFENLEGUNG.md, ki-protokoll.csv
   ├─ cards/                   FORMAT.md (Kartenformat), SCHREIBEN.md (Schreibregeln, Humanizer-Prüfung)
   ├─ playtests/               Ablauf, Fragebogen, Berichte
   └─ review/                  Arbeitspakete C-xx und S-xx
```

---

## 5. Reihenfolge auf einen Blick

| Phase | Geschätzte Arbeit | Startet, wenn | Meilenstein | Go/No-Go-Frage (Konzept 15) |
| :--- | :--- | :--- | :--- | :--- |
| 0 Einrichtung | 2–3 Tage | sofort | M0: Projekt baut in CI und in der Cloud | Läuft Claude → Repo → Build → Download? |
| 0P Papier-Test | 1 Woche Vorbereitung, 1 Abend | sofort, **parallel zu 0** | MP: Regeln bestätigt | Will die Gruppe von sich aus eine zweite Partie? |
| 1 Prototyp | 3 Wochen | M0; Woche 2 nutzt die Ergebnisse aus MP | M1 | Lacht in 5 Testrunden mit fremden Gruppen jeder mindestens einmal laut? |
| 2 Clip-Test | 1 Woche | M1 | M2 | Läuft ein Clip deutlich besser als der Kanal-Schnitt? |
| 3 Vertical Slice | 4 Wochen | M1 (Code), Steam-Seite zusätzlich App-ID | M3: finaler Look, 3 Clubs, 200 Karten, Steam-Seite online | Hält der Look, wachsen Wunschlisten? |
| 4 Steam Playtest | 3 Wochen | M3 | M4 | Brechen < 5 % der Partien wegen Verbindungen ab? |
| 5 Start-Inhalt | 4 Wochen | M3; läuft teils parallel zu 4 | M5: Start-Umfang fertig | Ist alles aus Abschnitt 12 fertig und stabil? |
| 6 Start | laufend | M5 und Sebastians Entscheidung | M6: live | > 85 % positive Reviews in zwei Wochen? |

```mermaid
flowchart LR
    M0["M0 Einrichtung"] --> P1W1["Prototyp Woche 1: Lobby + Voice"]
    PAP["Papier-Test"] --> MP{"MP Regeln"}
    MP --> P1W2["Woche 2: Runde + Karten"]
    P1W1 --> P1W2 --> P1W3["Woche 3: Clubs"] --> M1{"M1 Go/No-Go"}
    M1 --> M2["M2 Clip-Test"]
    M1 --> VS["Vertical Slice"] --> M3{"M3"}
    S01["Partnerkonto"] --> APP["App-ID"] --> STORE["Steam-Seite"] --> M3
    M3 --> PT["Steam Playtest"] --> M4{"M4"}
    M3 --> INH["Start-Inhalt"]
    M4 --> M5{"M5 Start-Reife"}
    INH --> M5
    M5 --> M6["Start"]
```

**Steam-Vorläufe** (aus Two, Stand 04.12.2026, vor Nutzung neu prüfen): 21 Tage zwischen App-Gebühr und Veröffentlichung, Steuerprüfung bis zu 30 Tage, Store-Seite rund 7 Werktage vor dem Wunschtermin einreichen, „Demnächst“-Seite mindestens 2 Wochen vor dem Start. Deshalb das Partnerkonto **jetzt** beantragen.

---

## 6. Phase 0: Einrichtung

**Ziel:** Die Pipeline steht, bevor die erste Mechanik entsteht.

| # | Aufgabe | Wer | Was genau wird benötigt | Ab wann |
| :--- | :--- | :--- | :--- | :--- |
| 0.1 | Repo aus `_vorlage-dotnet` aufsetzen: Namen anpassen (Abschnitt 4), `core/` + `tests/` wie in Two, `CLAUDE.md`, `README.md`, Konzept nach `docs/konzept.md` (PR #1 mergen oder übernehmen) | **C** | – | sofort |
| 0.2 | CI (`ci.yml`) und `tools/setup-cloud.sh` aus der Vorlage übernehmen, Godot-Version aus `.godot-version` | **C** | – | nach 0.1 |
| 0.3 | Setup-Skript in der Cloud-Umgebung eintragen, Netzwerkfreigaben prüfen | **S** | Umgebungs-Einstellungen von Claude Code | nach 0.2 |
| 0.4 | Repo lokal klonen nach `E:\Claude\Spiele-Basis\projekte\you-are-not-allowed`, Ordner `assets\you-are-not-allowed\{quelle,generiert,referenzen}` anlegen, `git lfs install` | **S** (oder **C** per Remote Control mit Freigabe) | GitHub CLI ist auf dem PC angemeldet | nach 0.1 |
| 0.5 | Steamworks.NET wie in Two über die `.csproj` einbinden, App-ID 480 in `steam_appid.txt` (nur Entwicklung) | **C** | – | nach 0.1 |
| 0.6 | PS1-Shader und `Ps1Model` aus Two übernehmen, Palette als `docs/art/palette-32.hex` anlegen (Entwurf) | **C**, Palette **S** bestätigen | – | nach 0.1 |
| 0.7 | Datenformat der Karten (JSON-Schema) und `karten_linter.py` als ersten CI-Schritt | **C** | – | nach 0.1 |
| 0.8 | **Repo-Sichtbarkeit klären:** Das Repo ist zurzeit **öffentlich**. Für Konzept und Karten vor dem Start eher privat stellen (wie die anderen Spiel-Repos) | **S** | GitHub-Einstellungen | sofort |
| 0.9 | Steamworks-Partnerkonto beantragen (falls nicht schon für Two vorhanden; dann nur zweite App-Gebühr) | **S + E** | partner.steamgames.com, 100 $ je App | sofort |

**Stand 07.12.2026:** 0.1, 0.2, 0.5 und 0.6 (Shader, ohne Palette) sind umgesetzt: Gerüst aus Vorlage und Two, CI, Cloud-Setup, Steamworks.NET, Smoke- und Godot-Test. Offen: 0.3, 0.8, 0.9.

**Stand 07.12.2026 (2):** 0.4 erledigt (Klon unter `projekte\you-are-not-allowed`, Addons im Repo). 0.7 umgesetzt:
Kartenformat (`docs/cards/FORMAT.md`), Laden und Prüfen in `core/Cards`, automatische Tag-Prüfung der Aufträge in
`core/Rules/OrderCheck.cs`, `tools/karten_linter.py` als erster Schritt im CI-Job „Core-Tests“, Spiel lädt die
Karten aus `res://data/` (Smoke-Test prüft das auch im Export). Dazu die Sprachprüfung `tools/karten_sprache.py`
(humanizer-de, Hunspell, /humanizer-Regeln) als nicht blockierender CI-Bericht.

**Abnahme M0:** `main` baut grün in GitHub Actions (Windows + Linux), Claude kann in der Cloud `dotnet test` und headless Godot ausführen, Sebastian kann ein Build-Artefakt starten und sieht die leere Clubstraße.

---

## 7. Phase 0P: Papier-/Discord-Test

**Ziel (Konzept 15, Phase 0):** Ohne Code prüfen, ob das Grundspiel trägt. Läuft parallel zu Phase 0 und Prototyp Woche 1.

| # | Aufgabe | Wer | Was genau wird benötigt | Ab wann |
| :--- | :--- | :--- | :--- | :--- |
| 0P.1 | Entwurf von ~40 Rollen, ~40 Ausreden mit Notfall-Stichworten, ~20 Geheimzielen, ~15 Türsteher-Aufträgen, 6 Joker/Chaos-Karten direkt im JSON-Format (dient später als Startdeck) | **C** Entwurf | – | sofort |
| 0P.2 | Karten überarbeiten und final formulieren (Konzept 14: finale Texte selbst schreiben) | **S** | – | nach 0P.1 |
| 0P.3 | Druck-/Bildschirmfassung der Karten und Spielleiter-Blatt (Ablauf, Timer, Punkte-Zettel) aus den JSON-Daten erzeugen | **C** | – | nach 0P.2 |
| 0P.4 | 30-minütige Discord-Runde mit 4–5 Freunden; mitprüfen: Bann+Pflicht, Live-Wetten, Peak-Punkte (E-03), Beschwerde (E-04) | **S + E** | 4–5 Mitspieler, Discord | nach 0P.3 |
| 0P.5 | Auswertung und Regel-Anpassungen in `docs/konzept.md` eintragen | **C + S** | Notizen von Sebastian | nach 0P.4 |

**Stand 07.12.2026:** 0P.1 als Entwurf fertig: 40 Rollen, 40 Ausreden mit je 3 Notfall-Stichworten, 20 Geheimziele,
15 Aufträge, 6 Joker, 8 Clubs, alles DE/EN in `game/data/`, geprüft mit Karten-Linter, humanizer-de und dem
englischen Humanizer (`docs/cards/SCHREIBEN.md`). 0P.3 umgesetzt: `tools/karten_tabelle.py` erzeugt Lesefassung und
Tabelle, `tools/karten_druck.py` Druckkarten (A4, 3×3) und eine ausgeteilte Partie, Spielleiter-Bogen in
`docs/cards/PAPIERTEST.md`. Als Nächstes 0P.2 (**S**).

**Abnahme MP:** Die Gruppe will von sich aus eine zweite Partie, und auch Stille kommen ins Reden. E-03 und E-04 sind entschieden.

---

## 8. Phase 1: Digitaler Prototyp (3 Wochen)

**Ziel:** Beweisen, dass das Plädoyer an der Tür online mit Steam-Voice funktioniert und lustig ist. Greybox, ein Club Pflicht, zwei als Stretch.

### Woche 1: Lobby, Voice, Tür

| # | Aufgabe | Wer | Was genau wird benötigt | Ab wann |
| :--- | :--- | :--- | :--- | :--- |
| 1.1 | `INetTransport` für bis zu 8 Peers: Steam Networking Sockets über Valve-Relay, ENet (Test), Loopback (xUnit) | **C** | – | nach M0 |
| 1.2 | Steam-Lobby: erstellen, Freunde einladen, Einladungscode; App-ID 480 | **C** | – | nach M0 |
| 1.3 | **Voice-Spike:** `StartVoiceRecording`/`GetVoice`/`DecompressVoice` → Pakete über Sockets → `AudioStreamGenerator` + eigener `AudioBus` je Spieler | **C** | – | nach 1.2 |
| 1.4 | Lip-Sync über RMS aus dem PCM-Puffer (`jaw_pivot`), Schreischutz-Limiter je Bus | **C** | – | nach 1.3 |
| 1.5 | Clubstraße als Greybox: Tür, Spotlight, Schlange, Club-Bass mit Low-Pass 240 Hz ↔ 20 kHz in 0,2 s | **C** über godot-ai | Remote Control, Godot-Editor offen | nach M0 |
| 1.6 | Erste Blockbench-Blockouts: Gast-Grundkörper mit Sockets, Türsteher (doppelt so groß), Stahltür, 3 Hüte | **C** über Blockbench-MCP | Remote Control, Blockbench offen | nach M0 |
| 1.7 | Steamworks-Wrapper festlegen (E-13): Steamworks.NET wie in Two oder `Steamworks.NET.AnyCPU` | **C** Bericht, **S** entscheidet | – | Ende Woche 1 |
| 1.8 | **Echter Voice-Test:** 2, dann 4+ Spieler auf getrennten Rechnern; Echo ohne Headset prüfen | **S + E** | Freunde mit Steam-Konto, Build aus CI | Ende Woche 1 |

**Abnahme Woche 1:** Stabile Sprache für bis zu 8 Spieler ohne Echo oder merkliche Verzögerung (Konzept 15).

### Woche 2: Runde, Karten, Urteil

| # | Aufgabe | Wer | Was genau wird benötigt | Ab wann |
| :--- | :--- | :--- | :--- | :--- |
| 1.9 | Runden-State-Machine (5 Phasen) und Partie mit Akten in `core/`, xUnit-Tests für 3–8 Spieler | **C** | – | nach M0 |
| 1.10 | Host-autoritativer State-Sync (JSON-Snapshot nach jedem Schritt), Nachfolge-Liste schon im State | **C** | – | nach 1.1 |
| 1.11 | Karten-Draft mit Glücksrad, Rollen-Props am Avatar, 1 aus 2 Ausreden, Geheimziel, Auftrag | **C** | Startdeck aus 0P | nach 1.9 |
| 1.12 | Live-Wetten, Stempel-Urteil in Zeitlupe, Enthüllung, Punkte, VIP-Siegerehrung | **C** | – | nach 1.9 |
| 1.13 | 50–80 Karten inkl. Notfall-Stichworte, 4 Joker/Chaos-Karten; Linter grün | **C** Entwurf, **S** Text | – | nach MP |
| 1.14 | E-01 (Partielänge) und E-05 (Club-Wechsel) entscheiden | **S** | Zeitmessung aus 1.9 | Mitte Woche 2 |

**Abnahme Woche 2:** Eine komplette 3-Runden-Partie läuft ohne Softlock bis zur VIP-Siegerehrung, auch im headless Lauf mit 3 ENet-Clients.

**Stand 07.12.2026:** Kern von 1.9, 1.10, 1.11 und 1.12 sowie 1.1 mit Loopback und ENet sind umgesetzt und getestet; eine Partie läuft über Loopback und über echtes ENet mit 3 bis 8 Bots bis zur Siegerehrung (Spieltest `netz`, Grundform von 1.18). 1.5 steht als Greybox aus Code, und eine Partie gegen Bots ist mit Oberfläche spielbar (Spieltest `ui`). Glücksrad, Stempel und Megafon sind als Greybox-Effekte drin. Offen: Figuren (1.6) und der Test mit zweitem Steam-Konto (1.8). Details und Arbeitsannahmen in [PROTOTYP.md](PROTOTYP.md).

**Stand 07.12.2026 (2):** 1.1 (Steam-Transport über Steam Networking Messages mit Relay), 1.2 (Lobby bis 8, Einladen über das Overlay, Beitritt per Lobby-ID, Besitzer = Host, Bots auffüllbar) und der Voice-Spike 1.3 mit 1.4 (Bus und Limiter je Sprecher, Lip-Sync-Pegel, Megafon für den Türsteher in der Peak-Time) sind umgesetzt. Auf dem Spiele-PC geprüft: Steam-Init, Lobby und eine ganze Partie als Steam-Host mit Bots (Spieltest `steam`), und im Echo-Test hört Sebastian sich selbst, der Lip-Sync läuft mit (nach Anhebung um 12 dB und Begrenzung der Verzögerung). Client-Weg und Stimme über das Netz brauchen ein zweites Steam-Konto (1.8). Startschalter in [PROTOTYP.md](PROTOTYP.md#spielen).

**Stand 07.12.2026 (3):** 1.6 ist umgesetzt: Gast-Grundkörper mit Sockets (`head`, `jaw_pivot`, `hat_socket`, `glasses_socket`, `hand_socket`), Türsteher doppelt so groß, Stahltür und drei Hüte, gebaut über den Blockbench-MCP und mit gltfpack (`-noq`) nach `game/assets/models/`. Straße und Partie zeigen die Modelle, der Lip-Sync bewegt den Kiefer; die Greybox bleibt als Rückfall. Für die Stimme gibt es ein Noise-Gate auf der Sendeseite (−36 dBFS, 60 ms Anlauf, 200 ms Haltezeit), damit Tippen stumm bleibt. Offen bleibt 1.8.

**Stand 07.12.2026 (4):** Push-to-Talk als Einstellung (Mikro standardmäßig offen, Entscheidung Sebastians). 1.15 umgesetzt: Wortzähler im Techno-Bunker (grob aus Sprechstößen), Petz-Knopf mit Tröte, Funkfilter und Squelch in der Raumstation-Lounge. Mit echter Stimme erst in 1.8 prüfbar. 1.17 (Steam-Timeline-Markierungen) und 1.18 (Chaos-Bot-Test über ENet mit 6 Spielern und 12 Runden, Spieltest `chaos`) sind umgesetzt. 1.19: Unterlagen für die Testrunden liegen in `docs/playtests/` (Ablauf, Beobachtungsbogen, Fragebogen, Berichtsvorlage, Protokoll für den Steam-Test 1.8). 1.7: Bericht zu E-13 in `docs/review/E-13-STEAMWORKS.md`.

### Woche 3: Clubs, Clips, Tests

| # | Aufgabe | Wer | Was genau wird benötigt | Ab wann |
| :--- | :--- | :--- | :--- | :--- |
| 1.15 | Techno-Bunker (Wortzähler); Stretch: Seniorentanztee (Petz-Button), Raumstation-Lounge (Funkfilter + Squelch) | **C** | – | nach 1.12 |
| 1.16 | Megafon in der Peak-Time (Distortion + Slapback), Afterhour-Chaos-Karte | **C** | – | nach 1.12 |
| 1.17 | Steam-Timeline-Markierungen bei Urteil und Enthüllung | **C** | – | nach 1.12 |
| 1.18 | Chaos-Bot-Grundform: `godot --headless -- --test-lobby`, 6 Clients über ENet, 10 Runden, Punkte- und Karten-Sync prüfen | **C** | – | nach 1.10 |
| 1.19 | Playtest-Unterlagen (Ablauf, Fragebogen, Beobachtungsbogen) aus Two anpassen | **C** | – | Woche 3 |
| 1.20 | **5 Testrunden mit fremden Gruppen** | **S + E** | je 4–6 Personen, die nicht am Projekt beteiligt sind | nach 1.19 |
| 1.21 | Auswertung, Go/No-Go | **C** Auswertung, **S** entscheidet | Notizen, Fragebögen | nach 1.20 |

Host-Migration, Reconnect und der eigene Clip-Exporter sind laut Konzept bewusst **nicht** im Prototyp.

### Nacharbeiten aus der Kartenprüfung (11.12.2026)

Zwei externe Prüfrunden haben Regelfälle gefunden, die keine Kartentexte sind, sondern Code. Sie hängen an 1.12 und 1.15.

| # | Aufgabe | Wer | Was genau wird benötigt | Ab wann |
| :--- | :--- | :--- | :--- | :--- |
| 1.22 | E-04-Bremse: eine Beschwerde pro Spieler und Partie, eine Ja-Stimme verbraucht sie (`MatchEngine.VoteComplaint`, `RoundScoring`), mit Tests | **C** | – | erledigt 11.12.2026 |
| 1.23 | Geheimbund-Keller: Wer das Codewort sagt, kommt rein, ohne dass ein Bann als gebrochen zählt | **C** | – | erledigt 11.12.2026 |
| 1.24 | Raumstation-Lounge: Das vorgeschriebene „Over“ zählt nicht für den Englisch-Bann; die Clubregel gilt pro Redebeitrag statt pro Satz. Umgesetzt über das Auftrags-Tag `bans_english`, das der Club ausschließt | **C** | – | erledigt 11.12.2026 |
| 1.25 | Identitätsdiebstahl-Joker: nur spielbar, solange der Gast davor noch spricht; das Urteil gilt für die neue Rolle | **C** | – | erledigt 11.12.2026 |
| 1.26 | Joker-Vielfalt: zwei neue Wirkungen „Zeitlupe“ (15 Sekunden extra, der Türsteher fragt in Zeitlupe) und „Zweite Chance“ (nach einem Raus einen Satz nachlegen) in `JokerEffect` und MatchEngine; danach je Wirkung zwei bis drei Karten statt drei bis fünf | **C** Code und Entwurf, **S** Text | – | erledigt 11.12.2026 |

Der Kindergeburtstag ist im Duell schon ausgeschlossen (`docs/duel/SPEZIFIKATION.md`), Bot-Sprüche mit langen Wörtern brauchen dort keine eigene Regel.

**Abnahme M1:** In 5 Testrunden mit fremden Gruppen lacht jeder mindestens einmal laut. Entscheidung **S**: weiter, nachbessern (max. 2 Wochen) oder Konzept ändern.

---

## 9. Phase 2: Clip-Test (1 Woche)

| # | Aufgabe | Wer | Was genau wird benötigt | Ab wann |
| :--- | :--- | :--- | :--- | :--- |
| 2.1 | Hauptsprache für Clips festlegen (E-11) | **S** | – | vor 2.3 |
| 2.2 | Aufnahme-Hilfen im Build: Overlay mit Rollen- und Ausredekarte, Kamerafahrt aufs Urteil, Hochformat-Kamera als Testmodus | **C** | – | nach M1 · **umgesetzt 07.12.2026**, siehe PROTOTYP.md |
| 2.3 | Fünf echte Rundenausschnitte aufnehmen, schneiden, auf TikTok, X, YouTube Shorts posten | **S + E** | OBS oder Steam-Aufnahme, Schnittprogramm, Konten; Einverständnis der Mitspieler (Voice-Opt-In) | nach 2.2 |
| 2.4 | Auswertung der Zahlen | **C + S** | Statistiken der Plattformen | eine Woche nach 2.3 |

**Abnahme M2:** Mindestens ein Clip läuft deutlich besser als der Kanal-Schnitt.

---

## 10. Phase 3: Vertical Slice (4 Wochen)

| # | Aufgabe | Wer | Was genau wird benötigt | Ab wann |
| :--- | :--- | :--- | :--- | :--- |
| 3.1 | Stil der Figuren und Weg der finalen Modelle entscheiden (E-10), dazu `ART-BIBLE.md` | **S**, **C** Entwurf | Woche-1-Blockouts | Anfang Phase 3 |
| 3.2 | Prop-Bibliothek: ~10 Grundkörper, ~40 Hüte, ~20 Brillen, ~30 Accessoires; Blockouts | **C** über Blockbench | Remote Control | nach 3.1 |
| 3.3 | Feinschliff bzw. Bau der finalen Modelle (je nach E-10) und Texturen in Aseprite | **S** | Aseprite, Blockbench | nach 3.2 |
| 3.4 | Finaler Look der Clubstraße, Lighting-Presets und Neonschilder für 3 Clubs | **C + S** | – | nach 3.1 |
| 3.5 | 200 Karten mit Tags; Linter prüft Kompatibilität | **C** Entwurf, **S** final (E-15, E-16 vorher) | ggf. Co-Autoren | ab Phase 3 |
| 3.6 | **Host-Migration** über Nachfolge-Liste, **Reconnect** als „Auf Toilette“-Pappaufsteller, Türsteher-Abbruch (E-14) | **C** | – | ab Phase 3 |
| 3.7 | Chaos-Bot vollständig: erzwungener Host-Abbruch, Reconnect, in CI | **C** | – | nach 3.6 |
| 3.8 | Schutz in öffentlichen Lobbys: Stummschalten, Melden, Rauswerfen, Heiser-Pflaster | **C** | – | ab Phase 3 |
| 3.9 | Eigene App-ID einbauen, Steam-Seite „Demnächst“ mit Capsule, Screenshots, Text | **S**, **C** Texte und Screenshots | Partnerkonto, App-ID | sobald App-ID da |
| 3.10 | KI-Offenlegung (`KI-OFFENLEGUNG.md`) nach dem Muster aus Two, gegen aktuelle Valve-Regeln geprüft | **C** Entwurf, **S** final | – | vor 3.9 · Entwurf 07.12.2026 in [KI-OFFENLEGUNG.md](KI-OFFENLEGUNG.md) |
| 3.11 | Namensprüfung „Kommst hier nicht rein“ / „You Are Not Allowed“ (DPMA, EUIPO, Steam) | **C** Vorrecherche, **S** | – | vor 3.9 · Vorrecherche 07.12.2026 in [review/NAMENSPRUEFUNG.md](review/NAMENSPRUEFUNG.md) |

**Stand 07.12.2026 (5):** 3.6, 3.7 und 3.8 sind umgesetzt und getestet (Details in [PROTOTYP.md](PROTOTYP.md)). E-14 läuft mit Empfehlung a als Arbeitsannahme. Mit echten Menschen über Steam noch ungeprüft.

**Stand 07.12.2026 (6):** E-10 (b), E-15 (allein, Testgruppe liefert Ideen) und E-16 (frech, ab 16) sind entschieden. 3.1: [ART-BIBLE.md](ART-BIBLE.md) mit Palette `art/palette-32.hex` (von Sebastian bestätigt; alle Modelle danach auf die Palette gezogen). 3.4: Lighting-Presets und Neonschilder für alle 8 Clubs. 3.5: 200 Kartenentwürfe; die finalen Texte schreibt Sebastian. 3.2 (Prop-Bibliothek) läuft auf Sebastians PC in einem eigenen Pull Request.

**Stand 07.12.2026 (7):** 3.2 Grundkörper: 14 Körper für die Tier- und Essensrollen (`body_<id>.glb`) mit denselben Sockets wie der Gast; `Avatar.SetBody` setzt sie aus den `props` der Rollenkarte (Details in [PROTOTYP.md](PROTOTYP.md)).

**Abnahme M3:** finaler Look, drei Clubs, 200 Karten, Host-Migration und Reconnect laufen, Steam-Seite online.

---

## 11. Phase 4: Steam Playtest (3 Wochen)

| # | Aufgabe | Wer | Was genau wird benötigt | Ab wann |
| :--- | :--- | :--- | :--- | :--- |
| 4.1 | Steam Playtest einrichten, Build-Upload per `steamcmd` aus der CI | **S** (Steamworks), **C** (Skript) | Build-Account als GitHub-Secret | nach M3 |
| 4.2 | Verbindungs-Telemetrie ohne Server: Abbruchgrund lokal protokollieren, Spieler können Bericht exportieren | **C** | – | vor 4.3 · **umgesetzt 07.12.2026**, siehe PROTOTYP.md |
| 4.3 | Offener Test mit Streamern und Discord-Community | **S + E** | Discord-Server, Streamer-Kontakte | nach 4.1 |
| 4.4 | Fixes nach Auswertung | **C** | Berichte | laufend |

**Abnahme M4:** < 5 % der Partien brechen wegen Verbindungen ab.

---

## 12. Phase 5: Start-Inhalt (4 Wochen)

| # | Aufgabe | Wer | Was genau wird benötigt | Ab wann |
| :--- | :--- | :--- | :--- | :--- |
| 5.1 | Fünf Clubs (E-07), Zoo mit Pitch-Shift, Geheimbund-Keller (E-06) | **C** | – | nach M3 · **umgesetzt 07.12.2026** mit E-06 a und E-07 als Arbeitsannahme, siehe PROTOTYP.md |
| 5.2 | Voller Kartenumfang (~300/200/80/60/20), DE und EN, Stream-Safe-Deck | **S** Text, **C** Daten und Linter | ggf. Co-Autoren, Muttersprachler EN | nach M3 · Linter 07.12.2026: Props, Mindestmengen für 8 Spieler (auch Stream-Safe und Zoo), `--umfang` |
| 5.3 | Workshop: In-Game-Deck-Editor, Upload über `SteamUGC`, Host überträgt Decks an die Lobby | **C** | eigene App-ID | nach M3 · **Editor und Lobby-Übertragung umgesetzt 07.12.2026** (`--deck-editor`); Upload eingebaut, aber aus bis zur eigenen App-ID |
| 5.4 | Streamer-Modus mit Twitch-IRC-Abstimmung | **C** | – | nach M3 · **umgesetzt 07.12.2026** (`--twitch=KANAL`), siehe PROTOTYP.md; echte Twitch-Verbindung noch ungetestet |
| 5.5 | Öffentliche Lobbys mit Filter Sprache/Alter | **C** | – | nach 3.8 · **umgesetzt 07.12.2026** (`--steam-browse`, `--steam-host --public`), siehe PROTOTYP.md |
| 5.6 | Progression (Karrierelevel, Stempel, Kordeln), Ergebniskarte als Bild | **C** | – | nach M3 · **umgesetzt 07.12.2026**, siehe PROTOTYP.md; freischaltbare Hüte und Brillen offen |
| 5.7 | Gästelisten-Pass bzw. Demo und Vierer-Paket nach E-02; bei Valve klären | **S**, **C** Demo-Build | Valve-Support | vor M5 |
| 5.8 | Steam-Deck-Messung (60 FPS) | **S + E** | Steam Deck | vor M5 |

**Abnahme M5:** fünf Clubs, voller Kartenumfang, Workshop-Editor, Streamer-Modus, Clip-Markierungen; Chaos-Bot und Playtest-Werte stabil.

---

## 13. Phase 6: Start und Betrieb

- Start, wenn Sebastian das Spiel für fertig hält; Steam-Vorläufe rückwärts gerechnet (Abschnitt 5).
- Danach wöchentliche Fixes, alle 4–6 Wochen ein Inhalts-Update (neue Clubs, Kartenpakete), später Themenpakete.
- Nach dem Start: eigener 9:16-Clip-Exporter (E-08 b), Duell-Modus „Stammgast-Prüfung“ (E-09 b), weitere Sprachen.
- **Duell-Modus:** fertig spezifiziert in [duel/SPEZIFIKATION.md](duel/SPEZIFIKATION.md), Sprüche in [duel/SPRUECHE.md](duel/SPRUECHE.md), Datenformat in [duel/DATENFORMAT.md](duel/DATENFORMAT.md), Aufgaben D.1 bis D.24 in [duel/AUFGABEN.md](duel/AUFGABEN.md). Vorbereitung und Duell-Test (D.1 bis D.6) können schon vor dem Start laufen.
- **Abnahme M6:** > 85 % positive Reviews in den ersten zwei Wochen.

---

## 14. Externe Systeme und Konten

| System | Wofür | Wer bedient es | Kosten (Richtwert, vor Kauf prüfen) | Gebraucht ab |
| :--- | :--- | :--- | :--- | :--- |
| GitHub (Repo, Actions, LFS) | Code, CI, PRs | C arbeitet, S verwaltet Secrets | frei | Phase 0 |
| Cloud-Umgebung von Claude Code | Godot .NET, .NET 8 | S trägt Skript ein | im Abo | Phase 0 |
| Spiele-PC mit Godot, Blockbench, Aseprite, MCP-Servern | Modelle, Editor, Steam-Tests | C per Remote Control, S | vorhanden | Prototyp Woche 1 |
| Steam-Client, mehrere Konten | Voice- und Lobby-Tests mit App-ID 480 | S + Freunde | frei | Prototyp Woche 1 |
| Discord | Papier-Test, später Community | S | frei | Phase 0P |
| Steamworks-Partnerkonto | App-ID, Store, Playtest, Workshop | S | 100 $ je App | jetzt beantragen |
| Gewerbe/Steuer | Einnahmen | S | wie in Two | vor erster Einnahme |
| Playtester (fremde Gruppen) | Go/No-Go | S organisiert, C liefert Unterlagen | Zeit | Prototyp Woche 3 |
| Social Media, OBS, Schnittprogramm | Clip-Test, Marketing | S | frei | Phase 2 |
| Markenregister (DPMA, EUIPO) | Namensprüfung | S, C Vorrecherche | Prüfung frei | vor Steam-Seite |
| Steam Deck | Leistungstest | S | eigenes oder geliehenes Gerät | Phase 5 |
| Muttersprachler EN (später ES, PT-BR, FR) | Humor anpassen | S beauftragt | nach Wortzahl | Phase 5 |

---

## 15. Was Sebastian selbst tun muss

**Sofort**

1. Setup-Skript in der Cloud-Umgebung eintragen, sobald Claude es ins Repo gelegt hat (0.3).
2. Entscheiden, ob das Repo privat werden soll (0.8).
3. Steamworks-Partnerkonto bzw. zweite App beantragen (0.9).
4. 4–5 Freunde für den Papier-Test und 2–8 Steam-Konten für den Voice-Test in Woche 1 organisieren.
5. Repo lokal in die Spiele-Basis klonen (0.4), oder Claude per Remote Control dafür freigeben.

**Regelmäßig:** Pull Requests prüfen und mergen, anspielen, Go/No-Go am Phasenende.

**Handarbeit, die nicht an Claude geht:** finale Kartentexte und Notfall-Stichworte, Feinschliff der Modelle und Texturen (je nach E-10), Palette, Clips und Trailer, alles in Steamworks, Verträge und Zahlungen, Kontakt zu Testern, Streamern und Übersetzern.

---

## 16. Offene Entscheidungen und ihr spätester Zeitpunkt

Aus [konzept.md](konzept.md) Abschnitt 17. **Stand 12.12.2026: alle entschieden.** Die Spalte „Spätestens bis“ bleibt als Nachweis stehen.

| ID | Frage | Spätestens bis | Entscheidung |
| :--- | :--- | :--- | :--- |
| E-03 | Doppelte Punkte in der Peak-Time | Papier-Test (0P.4) | **Entschieden (10.12.2026):** a) alle Punkte doppelt, auch Türsteher; im Papier-Test auf Fairness beobachten |
| E-04 | Beschwerde löst „Gefeuert!“ aus? | Papier-Test | **Entschieden (10.12.2026):** a) Beschwerde löst „Gefeuert!“ aus, jeder Spieler hat nur eine Beschwerde pro Partie; die Bremse ist seit 11.12.2026 im Code (1.22) |
| E-13 | Steamworks-Wrapper | Ende Prototyp Woche 1 | **Entschieden (07.12.2026): sofort auf Steamworks.NET.AnyCPU (SDK 1.65)**; Two bleibt vorerst auf Steamworks.NET 2024.8.0 |
| E-01 | Partielänge bei 6–8 Spielern | Prototyp Woche 2 | **Entschieden (10.12.2026):** b) „Kurze Nacht“ ab 6 Spielern Standard, „Volle Nacht“ als Option; so schon im Code |
| E-05 | Club-Wechsel je Runde oder je Partie | Prototyp Woche 2 | **Entschieden (10.12.2026):** a) jede Runde, VIP wählt den Startclub |
| E-11 | Hauptsprache für Clips und Steam-Seite | vor dem Clip-Test | **Entschieden (10.12.2026):** Englisch zuerst, Deutsch als zweite Sprache |
| E-10 | Wer baut finale Figuren, welcher Stil | Anfang Vertical Slice | **Entschieden (07.12.2026):** b) Claude in Blockbench, mit KI-Offenlegung |
| E-15 | Wer schreibt die Karten | Anfang Vertical Slice | **Entschieden (07.12.2026):** Sebastian allein, Testgruppe liefert Ideen |
| E-16 | Altersfreigabe | Anfang Vertical Slice | **Entschieden (07.12.2026):** frech, ab 16, Stream-Safe-Schalter |
| E-14 | Türsteher verliert Verbindung | Vertical Slice (3.6) | **Entschieden (10.12.2026):** a), so schon im Code (3.6) |
| E-02 | Gästelisten-Pass oder Vierer-Paket | vor der Steam-Seite | **Entschieden (10.12.2026):** a) nur Gästelisten-Pass, kein Vierer-Paket |
| E-06, E-07 | Geheimbund-Einlass, Start-Clubs | Anfang Phase 5 | **Entschieden (10.12.2026):** E-06 a (zusätzlich), E-07 wie empfohlen; beides schon im Code (5.1) |
| E-08 | Clip-Funktion zum Start | Anfang Phase 5 | **Entschieden (10.12.2026):** a) Timeline zum Start, b) als Update |
| E-09 | Duell-Modus | Anfang Phase 5 | **Entschieden (10.12.2026):** b) als Update mit aufgenommenen Sprüchen; Spezifikation in [duel/](duel/SPEZIFIKATION.md) |
| E-12 | Vor-Ort-Modus mit Handys | nach dem Start | **Entschieden (10.12.2026):** nein |
| E-17 | Mehrere Spieler an einem Rechner (Couch-Modus) | nach dem Steam-Playtest (Phase 4) | **Entschieden (12.12.2026):** d) Handys im eigenen WLAN als geheimer zweiter Bildschirm, ca. 14 bis 18 Tage; Prüfung in [review/AN-EINEM-RECHNER.md](review/AN-EINEM-RECHNER.md) |
| E-18 | Mitspielen ohne eigene Kopie | vor der Store-Seite (zweite App-ID) | **Entschieden (12.12.2026):** Friend Pass als kostenlose Steam-App, die nur Lobbys beitreten kann; statt Remote Play Together |

**Stand 10.12.2026:** Sebastian hat E-01 bis E-09, E-11, E-12 und E-14 entschieden; damit sind alle Entscheidungen getroffen. Fast alles entspricht den bisherigen Arbeitsannahmen und ist schon so im Code. Neu und noch umzusetzen ist nur die Bremse bei E-04 (eine Beschwerde pro Spieler und Partie; eine Ja-Stimme verbraucht sie) in `MatchEngine.VoteComplaint` und `RoundScoring`, mit Tests (Aufgabe 1.22). Das Duell (E-09 b) ist fertig spezifiziert, siehe Abschnitt 13.

**Abweichung vom Konzept, ohne Entscheidung nötig:** Konzept 13.1 nennt „Godot 4, mind. 4.3“. Der Plan nutzt **Godot 4.7.2 .NET**, die Version aus der Spiele-Basis. Das erfüllt die Vorgabe; beim Merge bitte in `konzept.md` nachtragen.

---

## 17. Arbeitsweise mit Claude Code

**Ablauf einer Aufgabe** (wie in Two): Aufgabe nach Nummer aus diesem Plan → Claude arbeitet auf eigenem Branch, schreibt Code und Tests, lässt Build und Tests laufen → Pull Request mit Beschreibung und, wo sinnvoll, Screenshot aus dem headless Build (`--write-movie`) → Sebastian spielt den CI-Build an und merged.

**Was Claude selbst prüfen kann:** Kompilieren, xUnit und gdUnit4Net, headless Partien mit bis zu 8 ENet-Clients auf einem Rechner (Chaos-Bot), Punkte-Abrechnung, State-Größe < 8 KB, Audio-Signalweg mit eingespielten Testdateien statt Mikro, Karten-Linter, Bildprüfung über Einzelbilder.

**Was Claude nicht prüfen kann:** ob Plädoyers lustig sind, echte Steam-Voice zwischen mehreren Konten, Echo ohne Headset, Steam Deck, alles hinter einem Login.

**Wo gearbeitet wird:** Code, Tests, Daten und Doku in der Cloud (gleicher Repo-Stand). Modelle, Godot-Editor-Arbeit über godot-ai und Steam-Tests per Remote Control auf dem Spiele-PC im Projektordner. Läuft der PC nicht, geht es in der Cloud weiter, wie in Two (Skript-Paare `.ps1`/`.sh`).

**Konventionen:** LF-Zeilenenden, UTF-8, Deutsch für Doku und Commits; UI-Texte in `game/locale/texts.csv` (DE/EN), Karten als JSON; Kern-Logik in `core/` mit Testabdeckung ≥ 85 % in der CI (wie Two); Herkunft jedes Assets in `docs/ASSETS.md`, jede KI-Erzeugung im KI-Protokoll; Arbeitspakete als C-xx/S-xx in `docs/review/`.

---

## 18. Risiken für den Plan

| Risiko | Auswirkung | Gegenmaßnahme |
| :--- | :--- | :--- |
| Steam-Voice über `AudioStreamGenerator` hakt oder hat Latenz | Kernversprechen fällt | Voice-Spike als allererste Aufgabe (1.3), echter Test Ende Woche 1; Ausweg: Spiel-Voice aus, Discord nebenher (Konzept 13.2) |
| Two-Netzcode ist für 2 Spieler gebaut | mehr Arbeit als erwartet | nur Muster übernehmen, Mehr-Peer-Transport in Woche 1 neu, mit ENet-Tests ab Tag 1 |
| Mehrere Steam-Instanzen laufen nicht auf einem Rechner | Claude kann Steam-Pfad nicht allein testen | ENet-Test-Transport für Automatik, echte Steam-Tests als S+E-Termine |
| Zu wenige Testgruppen | Go/No-Go verzögert sich | Testtermine früh planen, Papier-Test-Gruppe weiter nutzen, Discord-Community ab Phase 3 |
| Kartenschreiben ist Handarbeit in großer Menge | Phase 3 und 5 verzögern sich | Claude liefert Entwürfe und Linter, E-15 früh entscheiden |
| Modell-Feinschliff durch eine Person | Engpass wie in Two | Prop-Bibliothek statt Einzelmodelle, E-10 früh |
| Repo öffentlich | Konzept und Karten sind vor dem Start sichtbar | 0.8 |
| Steam-KI-Regeln ändern sich | Offenlegung passt nicht | vor jeder Store-Änderung neu prüfen, KI-Protokoll führen |
| Go/No-Go fällt negativ aus | Plan ab dieser Phase hinfällig | eingeplant: max. 2 Wochen nachbessern, dann neu entscheiden |

---

**Quellen:** [konzept.md](konzept.md); Spiele-Basis (`README.md`, `werkzeuge/README.md`, `werkzeuge/engine.md`, `werkzeuge/programme.md`, `werkzeuge/mcp/mcp.md`, `werkzeuge/projekt-funde.md`, `projekte/_vorlage-dotnet/README.md`, `projekte/two-behind-the-wheel/docs/UMSETZUNGSPLAN.md`, `SETUP.md`, `WERKZEUGE.md`, `CLAUDE.md`), gelesen am 07.12.2026 ohne Änderung; NuGet: [Steamworks.NET](https://www.nuget.org/packages/Steamworks.NET), [Steamworks.NET.AnyCPU](https://www.nuget.org/packages/Steamworks.NET.AnyCPU/).
