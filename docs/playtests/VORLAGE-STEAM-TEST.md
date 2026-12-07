# Protokoll echter Steam-Test (Aufgabe 1.8)

Erst zu zweit, dann mit 4 oder mehr Personen, jeweils an getrennten Rechnern und nicht im selben Netz.

- Datum, Uhrzeit: ___ · Build/Commit: ___
- Host: Ort ___, Leitung ___ · Gäste: ___
- Alle mit **Kopfhörer**. In Steam unter Einstellungen → Sprache das richtige Mikro gewählt.

## Ablauf

1. Gäste starten das Spiel mit `--steam` und warten. Bei App 480 startet Steam das Spiel für eine Einladung nicht selbst.
2. Host startet mit `--steam-host` und lädt über „Freunde einladen“ ein. Kam die Einladung an? ja / nein · Beitritt in ___ s
3. Ersatzweg: Host kopiert die Lobby-ID, ein Gast startet mit `--steam-join=ID`. Hat das geklappt? ja / nein
4. In der Lobby einmal „Push-to-Talk (V)“ ein- und wieder ausschalten. Hört man nur mit gehaltener Taste? ja / nein
5. Eine ganze Nacht spielen. Fehlen Spieler, mit „Bot dazu“ auffüllen.
6. Darauf achten:
   - Peak-Time: Klingt der Türsteher bei allen durchs Megafon?
   - Raumstation-Lounge: Funkfilter und Rauschen nach jedem Satz?
   - Techno-Bunker: Zählt der Wortzähler über dem Türsteher ungefähr mit?
   - Bewegt sich der Mund der Figuren mit der Stimme?
7. Danach kurz tippen und reden: Schluckt das Noise-Gate das Tippen und lässt die Stimme durch? Schneidet es Wortanfänge ab, beim nächsten Mal mit `--voice-gate=-42` starten.
8. Die Logs beider Seiten an Claude geben (Windows: `%APPDATA%\Godot\app_userdata\Kommst hier nicht rein\logs\`).

## Eindruck (je Person)

| Frage | Host | Gast 1 | Gast 2 | Gast 3 |
| :--- | :--- | :--- | :--- | :--- |
| Stimme verständlich (ja / meistens / nein) | | | | |
| Verzögerung (keine / spürbar / störend) | | | | |
| Echo oder Pfeifen | | | | |
| Aussetzer (nie / selten / oft) | | | | |
| Tippen hörbar (ja / nein) | | | | |
| Abbruch? Wann? | | | | |

## Steam-Timeline

Nach der Nacht in der Steam-Aufnahme nachsehen: Sind Urteil, Enthüllung und VIP markiert, und schlägt Steam beim Urteil einen Clip vor? ja / nein
