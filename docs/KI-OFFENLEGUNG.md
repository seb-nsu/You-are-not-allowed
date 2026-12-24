# KI-Offenlegung für Steam (Entwurf)

**Stand:** 7. Dezember 2026 · **Plan:** 3.10 · **Status:** Entwurf von Claude, final entscheidet Sebastian. E-10 ist entschieden (b, 07.12.2026): Es gilt Fassung B

Dieses Dokument hält fest, wo im Projekt KI im Spiel steckt, und schlägt den Text für das Steam-Formular vor. Es wird vor dem Einreichen der Store-Seite (3.9) und noch einmal vor dem Release gegen die dann gültigen Valve-Regeln geprüft.

## Was Valve verlangt (Stand Januar 2026)

Das Formular im Steamworks-Partnerbereich hat zwei Teile, jeweils mit eigenen Ankreuzfeldern:

- **Vorab erzeugt (pre-generated):** Inhalte, die mit KI-Werkzeugen erstellt wurden und mit dem Spiel ausgeliefert werden, zum Beispiel Grafik, Ton, Text, Übersetzung. Dazu gehört auch, was auf der Store-Seite zu sehen ist.
- **Live erzeugt (live-generated):** Inhalte, die KI erst während des Spiels erzeugt. Dann muss man zusätzlich beschreiben, wie verhindert wird, dass rechtswidrige Inhalte entstehen.

Seit Januar 2026 steht im Formular ausdrücklich, dass Effizienzgewinne durch KI-Werkzeuge in der Entwicklungsumgebung nicht gemeint sind. Es geht um Inhalte, die mit dem Spiel ausgeliefert und von Spielern konsumiert werden. Ob Programmcode darunter fällt, sagt das Formular nicht ausdrücklich; die Formulierung spricht dafür, dass Code-Assistenten nicht angegeben werden müssen.

Quellen: [GamingOnLinux, 17.01.2026](https://gamingonlinux.com/2026/01/valve-tweak-steam-ai-disclosure-form-for-developers-to-clarify-its-for-content-consumed-by-players), [PC Gamer](https://www.pcgamer.com/software/ai/steam-updates-ai-disclosure-form-to-specify-that-its-focused-on-ai-generated-content-that-is-consumed-by-players-not-efficiency-tools-used-behind-the-scenes/). Vor dem Einreichen im Partnerbereich selbst nachlesen.

## Wo KI im Projekt steckt

| Bereich | Heute | Landet im Spiel? | Offenlegung |
| :--- | :--- | :--- | :--- |
| Programmcode, Tests, Werkzeuge | Claude Code schreibt den Großteil | ja, als Programm | nach dem Formular von 2026 nicht gemeint (Entwicklungswerkzeug) |
| Kartentexte (Rollen, Ausreden, Ziele, Aufträge, Joker, Codewörter) | Entwürfe von Claude | ja | **nur, wenn die finalen Texte KI-Entwürfe bleiben.** Schreibt Sebastian sie neu (Plan 0P.2), entfällt die Angabe |
| Englische Übersetzung | Rohentwurf von Claude | ja | wie Kartentexte: entfällt nur, wenn ein Mensch sie neu fasst; bloßes Korrekturlesen reicht eher nicht |
| 3D-Figuren, Frisuren, Kleidung, Hüte, Brillen, Tür | Claude baut sie über den Blockbench-MCP oder per Skript (`tools/blockbench/`) | ja | **offenlegen, wenn die finalen Modelle so entstehen** (E-10 b). Bei E-10 a (von Hand gebaut) entfällt es |
| Texturen | geplant von Hand in Aseprite | ja | keine |
| Symbole der Oberfläche, Spielsymbol, Texturen und Deko der Clubstraße | Claude schreibt sie als SVG und Code (24.12.2026) | ja | wie die 3D-Figuren: offenlegen, Satz in Fassung B um „Symbole und Straßentexturen“ ergänzen |
| Musik, Club-Bass | heute Platzhalter-Synth aus Code | ja | keine, solange keine KI-Musik (ACE-Step) verwendet wird |
| Stimmen | nur echte Spieler über Steam Voice | – | keine. Duell-Update (E-09 b, 10.12.2026): Platzhalter der Bot-Stimmen mit Fish Audio; bleiben KI-Stimmen im fertigen Spiel, Satz aus `duel/AUFGABEN.md` D.20 ergänzen |
| Bot-Sprüche im Duell (Texte) | Entwürfe von Claude, `duel/SPRUECHE.md` | ja, ab dem Duell-Update | wie Kartentexte |
| Referenzbilder, Moodboards (Gemini-Bild, Meshy) | nur unter `assets/…/referenzen` | nein | keine, solange sie nie ins Spiel oder auf die Store-Seite kommen |
| Store-Seite (Capsule, Screenshots, Trailer, Text) | noch nicht erstellt | ja | Screenshots aus dem Spiel erben dessen Angabe; KI-Text für die Beschreibung wäre anzugeben |
| Laufzeit-KI | keine | – | „live erzeugt“ bleibt leer |

## Vorschlag für das Formular

Zwei Fassungen, je nach Entscheidung E-10 und 0P.2.

**Fassung A (finale Modelle und Texte von Hand):** Kein Häkchen bei „vorab erzeugt“ und „live erzeugt“. Kein Text nötig.

**Fassung B (Modelle von Claude über Blockbench, Texte überarbeitete KI-Entwürfe):**

> DE: Die Blockfiguren, Hüte und Requisiten wurden mit Hilfe eines KI-Assistenten in Blockbench gebaut und anschließend von uns überarbeitet. Erste Entwürfe der Kartentexte und der englischen Übersetzung stammen von einem KI-Assistenten; alle Texte wurden von uns ausgewählt, umgeschrieben und geprüft. Während des Spiels erzeugt keine KI Inhalte.

> EN: The blocky characters, hats and props were built in Blockbench with help from an AI assistant and then reworked by us. First drafts of the card texts and the English translation came from an AI assistant; we selected, rewrote and checked every text. No AI generates content while you play.

## Protokoll

Damit die Angabe später stimmt, kommt jede neue KI-Nutzung, die im Spiel oder auf der Store-Seite landet, als Zeile in die Tabelle oben (Bereich, Werkzeug, Datum). `docs/ASSETS.md` vermerkt je Datei, ob sie von Hand oder mit KI entstand.

## Offen

- ~~E-10~~ entschieden: b, Modelle von Claude mit Offenlegung (07.12.2026).
- 0P.2: werden die Kartentexte vollständig von Sebastian neu geschrieben?
- Wer übersetzt final ins Englische?
