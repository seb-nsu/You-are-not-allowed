# Art-Bible „Kommst hier nicht rein“

**Stand:** 24. Dezember 2026 (Straße, Licht, Oberfläche und Karten überarbeitet, Abschnitte 6, 8 und 10) · **Plan:** 3.1, 3.2, 3.4 · **Status:** Entwurf von Claude. E-10 ist entschieden (b, siehe unten), die Palette hat Sebastian am 07.12.2026 bestätigt.

Diese Datei legt fest, wie alles aussieht, was im Spiel zu sehen ist. Sie gilt für Figuren, Props, Clubstraße, Neonschilder, Licht, Oberfläche und Karten. Wer ein neues Modell baut oder eine Farbe wählt, prüft es hier. Was hier nicht steht, entscheidet der Blick auf die Clubstraße im Spiel, nicht das Einzelbild in Blockbench.

## 1. Entscheidung E-10

Entscheidung Sebastians (07.12.2026): **b.** Claude baut Figuren und Props final in Blockbench über den Blockbench-MCP. Der KI-Einsatz wird auf Steam offengelegt (Fassung B in [KI-OFFENLEGUNG.md](KI-OFFENLEGUNG.md)). Jedes Modell steht vor dem Einbinden in [ASSETS.md](ASSETS.md) mit „KI beteiligt: ja“. Sebastian darf jedes Modell nacharbeiten; das ändert die Angabe nicht.

## 2. Schlüsselbild

Die Clubtür bei Nacht, eine Schlange verkleideter Figuren, ein riesiger Türsteher davor, Bass, der durch die Tür drückt. Jede Regel unten dient diesem Bild: Es muss in einem kleinen Stream-Fenster und auf einer Steam-Kapsel in 460 × 215 sofort lesbar sein.

## 3. Formsprache

**Kantig, aber mit runden Proportionen.** Alles besteht aus achsparallelen Quadern, wie es Blockbench nahelegt. Weich wirkt es durch die Verhältnisse, nicht durch Rundungen:

- Großer Kopf, kurze Beine. Der Gast ist 27,5 Einheiten (1,72 m) hoch, davon 4,5 Kopf: etwa ein Sechstel. Nicht auf realistische Achtel gehen.
- Kanten stufen statt runden: Eine „runde“ Form ist ein Quader mit zwei bis drei kleineren Quadern davor (Kuppel des Helms, Bauch der Banane).
- Keine gedrehten Würfel außer in 22,5°-Schritten, und nur, wo die Silhouette es braucht (Hexenhut-Spitze, Zauberstab).
- Wenige, große Teile: Ein Hut hat höchstens 20 Würfel, eine Brille höchstens 12, ein Handprop höchstens 16, ein Grundkörper höchstens 40.
- Keine Details unter 0,5 Einheiten (3 cm). Was kleiner ist, sieht man in 720p aus der Straßenkamera nicht.

**Silhouette vor Farbe.** Eine Rolle muss als schwarzer Umriss erkennbar sein. Das wichtigste Prop jeder Rolle ragt aus dem Körperumriss heraus: Hüte nach oben, Handprops seitlich, getragene Accessoires vorne über die Brust.

**Übertreiben.** Props sind etwa 1,3-mal so groß wie in echt. Eine Krone, die man erst suchen muss, hilft niemandem beim Plädoyer.

## 4. Maße und Sockets

16 Blockbench-Einheiten sind 1 m. Modelle blicken nach +Z (zur Straße), Fußpunkt im Ursprung.

| Figur | Höhe | Kopf | Hand-Socket |
| :--- | :--- | :--- | :--- |
| Gast (`gast_grundkoerper`) | 27,5 (1,72 m) | 6 × 4,5 × 6 | rechte Hand, (−5, 9,5, 0,5) |
| Türsteher (`tuersteher`, in der Straße ×2 skaliert) | 58 (3,6 m) | 12 × 9 × 12 | (−12, 18, 1) |

Sockets in jedem Körper: `head`, `jaw_pivot`, `hat_socket` (Scheitel), `glasses_socket` (Augenhöhe vor dem Gesicht), `hand_socket`. Props werden um ihren Socket herum gebaut:

- **Hut** (`hat_<id>`): Ursprung = Scheitelmitte; die Krempe sitzt bei y = −0,6 bis 0, damit der Hut nicht schwebt. Innenmaß wie der Kopf, 6 × 6.
- **Brille** (`glasses_<id>`): Ursprung = Mitte zwischen den Augen auf der Gesichtsfläche; Bügel laufen bis z = −3.
- **Handprop** (`accessory_<id>`, Slot `hand_socket`): Ursprung = Griffpunkt.
- **Getragenes Accessoire** (`accessory_<id>`, Slot `body`): im Raum des Gast-Grundkörpers gebaut, Ursprung am Fußpunkt.

Welcher Slot gilt, steht in `game/data/props/props.json`. Grundkörper der Tier- und Essensrollen (`body_<id>`) ersetzen den Gast-Körper und haben dieselben Sockets an den passenden Stellen.

## 5. Farbe und Textur

**Palette:** 32 Farben in [art/palette-32.hex](art/palette-32.hex) (Aseprite lädt `.hex` direkt). Von Sebastian bestätigt (07.12.2026, Plan 0.6).

| Gruppe | Farben | Wofür |
| :--- | :--- | :--- |
| Nacht und Grau (8) | `0a0a0e` bis `f6f2ea` | Asphalt, Wände, Anzüge, Metall, Weiß |
| Haut (4) | `f0c8a0`, `d6a07a`, `a8724e`, `6a4430` | Gesicht und Hände; jeder Gast-Körper gibt es in allen vier |
| Neon (8) | `ff2e88`, `ff5ad2`, `b44cff`, `4a5cff`, `1ee6ff`, `3dff8a`, `f6ff3a`, `ff7a1e` | **nur** für Leuchtendes: Neonschilder, Röhren, Lichtfarben, leuchtende Props (Zauberstab-Spitze, Lichtschwert) |
| Kostüm (12) | Rot, Weinrot, Gold, Gelb, Blau, Marine, Grün, Hellgrün, Lila, Rosa, Tweed, Braun | Kleidung, Hüte, Props |

Regeln:

- Neonfarben nie flächig für Kleidung, sonst konkurriert ein Hut mit dem Clubschild. Kleine Props dürfen Neon-Orange oder Neon-Pink tragen, wenn es die Sache verlangt (Karotte, Leitkegel, pinke Brille): Die Palette hat dafür keinen gedeckten Ton.
- Ein Prop hat zwei bis drei Farben, eine davon dunkel (Kante, Schatten, Band).
- Texturen: Props 16 × 16, Grundkörper 64 × 64, `Nearest`, keine Verläufe. Schattierung nur über eine dunklere Palettenfarbe auf der Unterseite.
- Die Kleidung des Gast-Körpers trägt die Spielerfarbe (aus dem Code). Props bleiben in ihren Farben, damit eine Krone gold ist, egal wer sie trägt.
- Alle Modelle in `art/blockbench/` sind auf die Palette gezogen (07.12.2026): Jede Texturfarbe wurde durch die nächste Palettenfarbe ersetzt, in `.bbmodel`, Roh-Export und gepacktem `.glb`. Neue Modelle nutzen die Palette von Anfang an.

## 6. Licht und Clubstraße

Die Straße ist dunkel. Drei Lichter erzählen die Szene:

1. **Türspot** von oben auf den Platz vor der Tür, warmweiß. Wer vorspricht, steht dort und ist die hellste Figur im Bild.
2. **Neonschild** über der Tür in der Clubfarbe; es färbt Wand und Türsteher von oben.
3. **Spalt hinter der Tür** in der Clubfarbe, sichtbar nur, wenn die Tür aufgeht.

Dazu kommen Füll-Lichter, damit die Schlange nicht im Schwarz verschwindet: eine Straßenlaterne von vorn, kleine Wandlampen und ein schwaches Umgebungslicht in der Nebenfarbe des Clubs. Sie bleiben immer schwächer als der Türspot. Kein Sonnenlicht, kein Mond als Lichtquelle.

**Fassade:** Backstein, Vordach, Plakate, Rollladen, Fenster, roter Teppich, Müllcontainer und eine durchhängende Kordel an Messingpfosten. Die Texturen malt `game/src/World/StreetTextures.cs` beim Start selbst (kleine Kacheln, `Nearest`). Leuchtendes bekommt Farbwerte über 1, damit der Glow greift.

**Lighting-Presets** je Club stehen in `game/data/clubs/looks.json`: Schild- und Röhrenfarbe, Glow im Türspalt, Umgebungs- und Nebelfarbe, Türspot-Farbe und -Stärke, Flackern. Dazu kommen Urteils-Akzente, die für alle Clubs gleich sind: grüner Blitz im Türspalt bei „rein“, rotes Nachglühen bei „nein“.

| Club | Grundfarbe | Nebenfarbe | Stimmung |
| :--- | :--- | :--- | :--- |
| Techno-Bunker | Cyan | Violett | kalt, harter Spot, Nebel dicht |
| Seniorentanztee | Gold | Rosa | warm, weicher Spot, kaum Nebel |
| Raumstation-Lounge | Blau | Cyan | kühl, leicht flackernd |
| Zoo nach Feierabend | Grün | Gelb | grünlich, Nebel mittel |
| Geheimbund-Keller | Rot | Weinrot | fast dunkel, Schild flackert |
| Hochzeit | Rosa | Weiß warm | hell, festlich |
| Kindergeburtstag | Gelb | Orange | bunt, hell |
| Superhelden-Bar | Orange | Blau | Comic-Kontrast |

## 7. Neonschilder

- Schrift in Großbuchstaben, eine Zeile, höchstens 16 Zeichen. Ist der Clubname länger, steht die Kurzform aus `looks.json` (`sign`) auf dem Schild.
- Aufbau: dunkle Trägerplatte, Schrift als leuchtende Röhre mit dunklem Rand, Röhrenrahmen in der Nebenfarbe, ein einfaches Symbol aus Röhrenstücken (Blitz, Tasse, Planet, Pfote, Schlüsselloch, Herz, Ballon, Stern).
- Symbole sind Linienzüge aus geraden Stücken, keine Kurven, keine Logos echter Marken.
- Flackern sparsam: höchstens ein Club flackert dauerhaft (Geheimbund-Keller), sonst nur kurz beim Clubwechsel.

## 8. Kamera und Bild

- Straßenkamera schräg von vorn rechts, Tür links im Drittel, Schlange läuft nach rechts aus dem Bild.
- Die Oberfläche ist für 1280 × 720 gebaut und wird in voller Fensterauflösung gezeichnet, die 3D-Szene mit höchstens 1080 Zeilen. Die PS1-Nachbearbeitung (15 Bit mit Dithering) liegt unter dem HUD.
- Das HUD nutzt nur Palettenfarben, Schrift ohne Neon-Glow, damit Texte lesbar bleiben. Alles Weitere in Abschnitt 10.

## 9. Prüfliste für ein neues Modell

1. Silhouette an der Figur in der Straßenkamera erkennbar?
2. Würfelzahl im Rahmen (Abschnitt 3)?
3. Nur Palettenfarben, Neon nur für Leuchtendes?
4. Ursprung und Socket richtig (Abschnitt 4), Prop sitzt am Gast und am Türsteher?
5. Quelle in `art/blockbench/`, Export mit `gltfpack -noq` nach `game/assets/models/`, Eintrag in `props.json` und `ASSETS.md`?

## 10. Oberfläche und Karten

Spiel und gedruckte Karten haben dieselbe Gestaltung. Im Spiel steht sie in `game/src/UI/Ui.cs` (Farben, Schriften, Knöpfe, Flächen) und `game/src/UI/CardView.cs` (Karten), auf Papier in `tools/papierspiel_design.py`. Wer hier etwas ändert, ändert beide Seiten.

**Schriften:** Anton für Titel, Zahlen und den wichtigsten Knopf, Barlow (Medium, Bold) für alles andere. Mehr Schriften gibt es nicht. Lange Texte werden kleiner gesetzt, nie abgeschnitten.

**Farbe je Kartenart**, immer im Kopf der Karte und nirgends mit anderer Bedeutung:

| Karte | Spiel | Druck | Symbol |
| :--- | :--- | :--- | :--- |
| Rolle | `ff2e88` | `ea3a80` | Ausweis, bei Tierrollen Pfote |
| Ausrede | `ff7a1e` | `f0852a` | Sprechblase |
| Geheimziel | `3dff8a` | `3bbf74` | Zielscheibe |
| Auftrag | `2f6fd0` | `2f66c9` | Klemmbrett |
| Joker | `b44cff` | `8a45d6` | Stern, dazu ein eigenes Symbol je Joker |
| Club | Clubfarbe | Schwarz mit Leuchtschild | Discokugel |

Die Druckfarben sind gedeckter, weil Neon auf Papier nicht leuchtet.

**Regeln für die Oberfläche:**

- Pink heißt „hier klicken“. Pro Ansicht gibt es genau einen pinken Hauptknopf, alles andere ist grau.
- Eigene Karten liegen unten links, die aktuelle Aufgabe unten rechts, die Gästeliste rechts, Entscheidungen in der Mitte. Text steht immer auf einer Fläche, nie direkt auf der Straße.
- Bann ist immer rot mit Verbotszeichen, Pflicht immer grün mit Haken. Farbe trägt nie allein die Bedeutung, ein Symbol oder Wort steht dabei.
- Merkmale (Tier, Hut, Brille …) stehen überall als Marke mit Symbol und Wort, denn danach urteilen die Aufträge.
- Namensschilder überdecken sich nicht: Wo es eng wird, steht nur der Name.
- Rollenkarten zeigen die Figur aus der Schlange. Im Spiel fotografiert `RolePortrait` sie live, für den Druck macht das `tools/portraits.sh`.

**Symbole** liegen als weiße SVG in `game/assets/ui/icons/` (64 × 64, eine Fläche, keine Verläufe): `tag_<merkmal>`, `kind_<kartenart>`, `joker_<id>`. Ein neuer Joker braucht ein Symbol mit seiner ID, sonst zeigt die Karte im Spiel den Stern.

**Vorbilder** (Recherche 24.12.2026): [Jackbox](https://www.builtinchicago.org/articles/jackbox-games-design-party-pack) (eine Aufgabe zur Zeit), [Balatro](https://blakecrosley.com/guides/design/balatro) (Farbe als Ordnung, Karte hebt sich beim Zeigen), [Techno Banter](https://www.thesixthaxis.com/?p=442473) (Clubtür in Low-Res mit modernem Licht), [Not Tonight 2](https://www.pcgamer.com/not-tonight-2-review) (Klemmbrett und Papiere). Grundregeln: [sieben HUD-Fehler](https://bootcamp.uxdesign.cc/7-obvious-beginner-mistakes-with-your-games-hud-from-a-ui-ux-art-director-d852e255184a), [drei Prinzipien für Spielkarten](https://danielsolisblog.blogspot.com/2024/02/three-principles-of-card-design.html).

## 11. Aussehen der Figuren und Clubs

**Figuren.** Jede Rolle ist entweder ein eigener Körper (Tier, Essen, Fabelwesen) oder ein Mensch aus Baukastenteilen: Hautton, Frisur, Haarfarbe, Bart, Kleidung, Hose. Was wer trägt, steht in `game/data/props/figures.json`. Das ist reine Optik; Regeln und Merkmale hängen nur an `props` und `tags` in `roles.json`.

- Die Rolle muss ohne Text erkennbar sein, auch als kleines Kartenbild. Ein großes Zeichen (Uniform, Schürze, Flügel) zählt mehr als drei kleine.
- Mindestens ein großes Kleidungsstück behält die Spielerfarbe (`kleidung…`), sonst findet man den Mitspieler nicht wieder.
- Hauttöne sind über alle Berufe und Rollen gemischt. Nur Vampir, Zombie, Teufel und Vogelscheuche haben eigene.
- Unter einem geschlossenen Hut verschwindet der obere Teil der Frisur (`oben…`), Seiten und Nacken bleiben.

**Bewegung.** `Puppet.cs` dreht Teile um ihr Gelenk und erkennt sie am Namen: `arm`, `hand`, `bein`, `schuh`, `fluegel`, jeweils mit `_r` oder `_l` am Ende. Neue Körper und Kleidung müssen sich daran halten, dann gehen, reden, jubeln und trauern sie von selbst. Kontrolle: `--no-match --screenshot=bild.png --view=motion`.

**Neue Teile** kommen in `tools/blockbench/figuren_bauen.py`: eine Funktion je Modell, danach das Skript laufen lassen und Godot importieren.

**Clubs.** Jeder Club hat eigene Deko in `ClubDecor.cs`. Links vom Türsteher steht ein großes Stück (Rakete, Torte, Boxentürme), über der Schlange hängt etwas an der Wand. Tür, Türsteher, Teppich und Schlange bleiben frei. Texte an der Wand stehen in `texts.csv`.

**Spielsymbol.** Der Türsteher vor der Neontür, Quelle `art/icon/icon.svg`. Es muss bei 16 Pixeln noch als Gesicht mit Sonnenbrille lesbar sein.
