# Herkunft der Assets

Jedes Asset, das ins Spiel kommt, steht hier **vor dem Einbinden**: woher es stammt, wer es gemacht hat, welche Lizenz gilt und ob KI beteiligt war. Grundlage für die KI-Offenlegung auf Steam (Konzept 14). KI-Erzeugungen zusätzlich im KI-Protokoll (`werkzeuge/ki-protokoll/ki_protokoll.py` der Spiele-Basis, Ausgabe `docs/ki-protokoll.csv`).

| Datei im Spiel | Quelle / Arbeitsdatei | Gemacht von | Lizenz | KI beteiligt | Datum |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `game/shaders/ps1*.gdshader*` | aus Two behind the wheel übernommen | Claude Code (Code) | eigenes Projekt | Code | 07.12.2026 |
| `game/assets/models/gast_grundkoerper.glb`, `tuersteher.glb`, `stahltuer.glb`, `hat_top_hat.glb`, `hat_cap.glb`, `hat_party.glb` (bis 07.12.2026 `hut_zylinder`, `hut_kappe`, `hut_partyhut`; mit den von Godot erzeugten `*_N.png`) | Blockouts in Blockbench 5.2.4 über den Blockbench-MCP, Quelle und Roh-Export in `art/blockbench/`, Kopie in `Spiele-Basis/assets/you-are-not-allowed/quelle/blockbench/`; einfarbige 16-px-Texturen, keine Vorlagen oder Referenzbilder | Claude Code (Würfel gesetzt, kein generatives Modell) | eigenes Projekt | ja, Claude Code hat die Würfel per MCP gesetzt | 07.12.2026 |
| `game/assets/models/hat_<id>.glb` für beret, chef_hat, crown, deerstalker, driver_cap, fire_helmet, helmet, nightcap, space_helmet, tricorn, veil, visor_helmet, witch_hat und `glasses_<id>.glb` für eye_mask, eye_patch, goggles, half_rims, reading_glasses, sunglasses (mit `*_N.png`) | Hut- und Brillen-Props der Rollenkarten (3.2), Blockouts in Blockbench 5.2.4 über den Blockbench-MCP, Quelle und Roh-Export in `art/blockbench/`, Kopie in `Spiele-Basis/assets/you-are-not-allowed/quelle/blockbench/`; einfarbige 16-px-Texturen, keine Vorlagen oder Referenzbilder; gltfpack `-noq` | Claude Code (Würfel gesetzt, kein generatives Modell) | eigenes Projekt | ja, Claude Code hat die Würfel per MCP gesetzt | 07.12.2026 |
| `game/assets/models/hat_<id>.glb` für 25 weitere Hüte (bicorne, beanie, bowler, bucket_hat, bunny_ears, cat_ears, cowboy_hat, devil_horns, fedora, flower_crown, halo, hard_hat, headphones, jester_hat, lampshade, mortarboard, police_cap, propeller_cap, sailor_cap, santa_hat, straw_hat, sweatband, tiara, traffic_cone, viking_helmet), `glasses_<id>.glb` für 14 weitere Brillen (anaglyph_glasses, aviators, cat_eye_glasses, disguise_glasses, heart_glasses, monocle, round_rims, safety_glasses, shutter_shades, ski_goggles, star_glasses, swim_goggles, thick_rims, vr_headset) und `accessory_<id>.glb` für 30 Accessoires (Liste in `game/data/props/props.json`), jeweils mit `*_N.png` | Props-Bibliothek (3.2), Blockouts in Blockbench 5.2.4 über den Blockbench-MCP, Quelle und Roh-Export in `art/blockbench/`, Kopie in `Spiele-Basis/assets/you-are-not-allowed/quelle/blockbench/`; einfarbige 16-px-Texturen, keine Vorlagen oder Referenzbilder; gltfpack `-noq`. Sammelbild zur Sichtprüfung in `Spiele-Basis/assets/you-are-not-allowed/generiert/props_bibliothek_sammelbild.png` | Claude Code (Würfel gesetzt, kein generatives Modell) | eigenes Projekt | ja, Claude Code hat die Würfel per MCP gesetzt | 07.12.2026 |
| `game/assets/models/body_<id>.glb` für banana, bedsheet, cucumber, flamingo, frog, goldfish, hamster, mummy, penguin, raccoon, robot, sheep, sloth, yeti (mit `*_N.png`) | Grundkörper der Tier- und Essensrollen (3.2): Würfel als Zahlen im Skript `Spiele-Basis/assets/you-are-not-allowed/quelle/blockbench/koerper_bauen.py` geschrieben, das daraus die `.bbmodel` erzeugt; in Blockbench 5.2.4 geöffnet und über den Blockbench-MCP als glTF exportiert. Quelle und Roh-Export in `art/blockbench/`, Kopie in `Spiele-Basis/assets/you-are-not-allowed/quelle/blockbench/`; einfarbige 16-px-Texturen aus der Palette, keine Vorlagen oder Referenzbilder; gltfpack `-noq -kn`. Sammelbilder in `Spiele-Basis/assets/you-are-not-allowed/generiert/koerper_sammelbild_vorn.png` und `_seite.png` | Claude Code (Würfel per Skript, kein generatives Modell) | eigenes Projekt | ja, Claude Code hat die Würfel festgelegt | 07.12.2026 |
| `game/assets/music/club_<id>.ogg` für techno_bunker, senior_tea_dance, space_lounge, zoo_after_hours, secret_cellar, wedding, kids_party, superhero_bar (mit `.ogg.import`, `loop=true`) | Club-Loops je Club (Musik hinter der Tür, `ClubBass`): ACE-Step 1.5 turbo über ComfyUI (`werkzeuge/skripte/ace_step.py` der Spiele-Basis), je Club zwei 90-s-Kandidaten, Prompts und Seeds in `Spiele-Basis/assets/you-are-not-allowed/generiert/ace-step/prompts.json`. Gewählt der Kandidat mit der längsten Musik (Stille unter −45 dB abgezogen), daraus ein Loop aus ganzen Takten (Vielfaches von 8) ab dem ersten Taktanfang nach 4 s, Nahtstelle mit 1 Takt Equal-Power-Überblendung aus der Fortsetzung; ringförmig auf −14 LUFS normalisiert (ffmpeg loudnorm zweistufig, TP −1,5), Vorbis `-q:a 4`, 44,1 kHz, Stereo. Loop-WAVs und `loops.json` in `…/ace-step/loops/` | ACE-Step 1.5 turbo (Musik), Claude Code (Prompts, Auswahl, Schnitt) | Code MIT, Model Card MIT mit ausdrücklicher kommerzieller Nutzung der Ausgaben (Gewichte-Repo ohne LICENSE-Datei, Comfy-Org-Repo als apache-2.0 getaggt) | ja, KI-generiert, auf Steam offenlegen | 08.12.2026 |
| `game/assets/fonts/Anton-Regular.ttf`, `Barlow-Medium.ttf`, `Barlow-Bold.ttf` | Google Fonts ([Anton](https://fonts.google.com/specimen/Anton), [Barlow](https://fonts.google.com/specimen/Barlow)) | Vernon Adams u. a. (Anton), Jeremy Tribby (Barlow) | SIL Open Font License 1.1, Lizenztexte liegen daneben (`*-OFL.txt`) | nein | 24.12.2026 |
| `game/assets/ui/icons/*.svg` (Merkmale, Kartenarten, Joker, Bedienung) | direkt als SVG-Pfade geschrieben, keine fremde Vorlage; auch auf den gedruckten Karten | Claude Code | eigenes Projekt | ja (Claude) | 24.12.2026 |
| Texturen der Clubstraße (Backstein, Pflaster, Plakate, Rollladen; keine Dateien) | malt `game/src/World/StreetTextures.cs` beim Start | Claude Code (Code) | eigenes Projekt | ja (Claude) | 24.12.2026 |
| Rollenporträts (keine Dateien im Repo) | Aufnahmen der eigenen Figuren, live in `RolePortrait.cs`, für den Druck `tools/portraits.sh` nach `build/portraits/` | Spiel selbst | eigenes Projekt | wie die Modelle oben | 24.12.2026 |

Gewählte Kandidaten der Club-Loops (Kandidat, Seed, BPM, Loop-Start, Länge):

- techno_bunker: Kandidat 1, Seed 1234650936, 128 BPM, ab 4,01 s, 32 Takte = 60,00 s
- senior_tea_dance: Kandidat 2, Seed 792128516, 110 BPM, ab 4,36 s, 24 Takte = 52,36 s
- space_lounge: Kandidat 1, Seed 194584421, 100 BPM, ab 6,31 s, 24 Takte = 57,60 s
- zoo_after_hours: Kandidat 2, Seed 701007988, 122 BPM, ab 5,84 s, 32 Takte = 62,95 s
- secret_cellar: Kandidat 1, Seed 150987389, 90 BPM, ab 5,15 s, 24 Takte = 64,00 s
- wedding: Kandidat 1, Seed 121407338, 120 BPM, ab 4,51 s, 32 Takte = 64,00 s
- kids_party: Kandidat 1, Seed 1928926826, 125 BPM, ab 4,35 s, 32 Takte = 61,44 s
- superhero_bar: Kandidat 2, Seed 729514583, 130 BPM, ab 5,54 s, 32 Takte = 59,08 s

## Fremde Bibliotheken und Addons

| Name | Version | Lizenz | Wofür | Im Export |
| :--- | :--- | :--- | :--- | :--- |
| Godot Engine (.NET) | 4.7.2 | MIT | Engine | ja |
| Steamworks.NET.AnyCPU | 2026.165.2 | MIT | Steam-Anbindung | ja (mit `steam_api`, Steamworks SDK Redistributable) |
| godot-ai | 4.5.3 | MIT | Editor-Steuerung durch Claude | nein (Export-Filter) |
| GdUnit4 / gdUnit4Net | 6.2.3 / API 5.0.0 | MIT | Tests | nein |
| Aseprite Wizard | 9.8.0 | MIT | Aseprite-Import | nein |

**07.12.2026:** Alle Texturen der Blockbench-Modelle (`art/blockbench/*.bbmodel`, `*_roh.glb`, `game/assets/models/*.glb`) per Skript auf die bestätigte 32-Farben-Palette (`docs/art/palette-32.hex`) gezogen: jede Farbe durch die nächste Palettenfarbe ersetzt, Geometrie unverändert.
