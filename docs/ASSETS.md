# Herkunft der Assets

Jedes Asset, das ins Spiel kommt, steht hier **vor dem Einbinden**: woher es stammt, wer es gemacht hat, welche Lizenz gilt und ob KI beteiligt war. Grundlage für die KI-Offenlegung auf Steam (Konzept 14). KI-Erzeugungen zusätzlich im KI-Protokoll (`werkzeuge/ki-protokoll/ki_protokoll.py` der Spiele-Basis, Ausgabe `docs/ki-protokoll.csv`).

| Datei im Spiel | Quelle / Arbeitsdatei | Gemacht von | Lizenz | KI beteiligt | Datum |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `game/shaders/ps1*.gdshader*` | aus Two behind the wheel übernommen | Claude Code (Code) | eigenes Projekt | Code | 07.12.2026 |
| `game/assets/models/gast_grundkoerper.glb`, `tuersteher.glb`, `stahltuer.glb`, `hut_zylinder.glb`, `hut_kappe.glb`, `hut_partyhut.glb` (mit den von Godot erzeugten `*_N.png`) | Blockouts in Blockbench 5.2.4 über den Blockbench-MCP, Quelle und Roh-Export in `art/blockbench/`, Kopie in `Spiele-Basisassetsyou-are-not-allowedquellelockbench`; einfarbige 16-px-Texturen, keine Vorlagen oder Referenzbilder | Claude Code (Würfel gesetzt, kein generatives Modell) | eigenes Projekt | ja, Claude Code hat die Würfel per MCP gesetzt | 07.12.2026 |

## Fremde Bibliotheken und Addons

| Name | Version | Lizenz | Wofür | Im Export |
| :--- | :--- | :--- | :--- | :--- |
| Godot Engine (.NET) | 4.7.2 | MIT | Engine | ja |
| Steamworks.NET.AnyCPU | 2026.165.2 | MIT | Steam-Anbindung | ja (mit `steam_api`, Steamworks SDK Redistributable) |
| godot-ai | 4.4.2 | MIT | Editor-Steuerung durch Claude | nein (Export-Filter) |
| GdUnit4 / gdUnit4Net | 6.2.3 / API 5.0.0 | MIT | Tests | nein |
| Aseprite Wizard | 9.8.0 | MIT | Aseprite-Import | nein |
