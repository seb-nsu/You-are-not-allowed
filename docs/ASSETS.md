# Herkunft der Assets

Jedes Asset, das ins Spiel kommt, steht hier **vor dem Einbinden**: woher es stammt, wer es gemacht hat, welche Lizenz gilt und ob KI beteiligt war. Grundlage für die KI-Offenlegung auf Steam (Konzept 14). KI-Erzeugungen zusätzlich im KI-Protokoll (`werkzeuge/ki-protokoll/ki_protokoll.py` der Spiele-Basis, Ausgabe `docs/ki-protokoll.csv`).

| Datei im Spiel | Quelle / Arbeitsdatei | Gemacht von | Lizenz | KI beteiligt | Datum |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `game/shaders/ps1*.gdshader*` | aus Two behind the wheel übernommen | Claude Code (Code) | eigenes Projekt | Code | 07.12.2026 |
| `game/assets/models/gast_grundkoerper.glb`, `tuersteher.glb`, `stahltuer.glb`, `hat_top_hat.glb`, `hat_cap.glb`, `hat_party.glb` (bis 07.12.2026 `hut_zylinder`, `hut_kappe`, `hut_partyhut`; mit den von Godot erzeugten `*_N.png`) | Blockouts in Blockbench 5.2.4 über den Blockbench-MCP, Quelle und Roh-Export in `art/blockbench/`, Kopie in `Spiele-Basis/assets/you-are-not-allowed/quelle/blockbench/`; einfarbige 16-px-Texturen, keine Vorlagen oder Referenzbilder | Claude Code (Würfel gesetzt, kein generatives Modell) | eigenes Projekt | ja, Claude Code hat die Würfel per MCP gesetzt | 07.12.2026 |
| `game/assets/models/hat_<id>.glb` für beret, chef_hat, crown, deerstalker, driver_cap, fire_helmet, helmet, nightcap, space_helmet, tricorn, veil, visor_helmet, witch_hat und `glasses_<id>.glb` für eye_mask, eye_patch, goggles, half_rims, reading_glasses, sunglasses (mit `*_N.png`) | Hut- und Brillen-Props der Rollenkarten (3.2), Blockouts in Blockbench 5.2.4 über den Blockbench-MCP, Quelle und Roh-Export in `art/blockbench/`, Kopie in `Spiele-Basis/assets/you-are-not-allowed/quelle/blockbench/`; einfarbige 16-px-Texturen, keine Vorlagen oder Referenzbilder; gltfpack `-noq` | Claude Code (Würfel gesetzt, kein generatives Modell) | eigenes Projekt | ja, Claude Code hat die Würfel per MCP gesetzt | 07.12.2026 |
| `game/assets/models/hat_<id>.glb` für 25 weitere Hüte (bicorne, beanie, bowler, bucket_hat, bunny_ears, cat_ears, cowboy_hat, devil_horns, fedora, flower_crown, halo, hard_hat, headphones, jester_hat, lampshade, mortarboard, police_cap, propeller_cap, sailor_cap, santa_hat, straw_hat, sweatband, tiara, traffic_cone, viking_helmet), `glasses_<id>.glb` für 14 weitere Brillen (anaglyph_glasses, aviators, cat_eye_glasses, disguise_glasses, heart_glasses, monocle, round_rims, safety_glasses, shutter_shades, ski_goggles, star_glasses, swim_goggles, thick_rims, vr_headset) und `accessory_<id>.glb` für 30 Accessoires (Liste in `game/data/props/props.json`), jeweils mit `*_N.png` | Props-Bibliothek (3.2), Blockouts in Blockbench 5.2.4 über den Blockbench-MCP, Quelle und Roh-Export in `art/blockbench/`, Kopie in `Spiele-Basis/assets/you-are-not-allowed/quelle/blockbench/`; einfarbige 16-px-Texturen, keine Vorlagen oder Referenzbilder; gltfpack `-noq`. Sammelbild zur Sichtprüfung in `Spiele-Basis/assets/you-are-not-allowed/generiert/props_bibliothek_sammelbild.png` | Claude Code (Würfel gesetzt, kein generatives Modell) | eigenes Projekt | ja, Claude Code hat die Würfel per MCP gesetzt | 07.12.2026 |

## Fremde Bibliotheken und Addons

| Name | Version | Lizenz | Wofür | Im Export |
| :--- | :--- | :--- | :--- | :--- |
| Godot Engine (.NET) | 4.7.2 | MIT | Engine | ja |
| Steamworks.NET.AnyCPU | 2026.165.2 | MIT | Steam-Anbindung | ja (mit `steam_api`, Steamworks SDK Redistributable) |
| godot-ai | 4.4.2 | MIT | Editor-Steuerung durch Claude | nein (Export-Filter) |
| GdUnit4 / gdUnit4Net | 6.2.3 / API 5.0.0 | MIT | Tests | nein |
| Aseprite Wizard | 9.8.0 | MIT | Aseprite-Import | nein |

**07.12.2026:** Alle Texturen der Blockbench-Modelle (`art/blockbench/*.bbmodel`, `*_roh.glb`, `game/assets/models/*.glb`) per Skript auf die bestätigte 32-Farben-Palette (`docs/art/palette-32.hex`) gezogen: jede Farbe durch die nächste Palettenfarbe ersetzt, Geometrie unverändert.
