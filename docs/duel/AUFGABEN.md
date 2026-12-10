# Stammgast-Prüfung: Aufgaben

**Stand:** 10. Dezember 2026 · **Grundlage:** [SPEZIFIKATION.md](SPEZIFIKATION.md), E-09 b · **Einordnung:** Update nach dem Start ([Umsetzungsplan, Abschnitt 13](../UMSETZUNGSPLAN.md#13-phase-6-start-und-betrieb))

Kürzel wie im Umsetzungsplan: **C** macht Claude Code im Repo, **S** braucht Sebastian, **E** braucht ein externes System oder Menschen. Wie dort gibt es keine Festtermine; die Reihenfolge folgt den Abhängigkeiten.

---

## Reihenfolge auf einen Blick

```
D.1 Sprüche freigeben ──► D.4 Platzhalter-Stimmen ──► D.5 Duell-Test ──► D.6 Zahlen anpassen
        │                                                                   │
        └──► D.7 Daten ──► D.8 Linter                                       ▼
                 └──► D.9–D.14 Kern (xUnit) ──► D.15–D.19 Spiel ──► D.21 Steam-Probe ──► D.22 Veröffentlichung
D.2 Englisch gegenlesen ──► D.20 finale Aufnahmen ──────────────────────────┘
```

D.5 kann vor jeder Zeile Spielcode laufen. Was der Test ändert, landet über D.6 in `duel.json` und in der Spezifikation, bevor D.9 beginnt.

## Vorbereitung (vor dem Bau)

| # | Aufgabe | Wer | Was genau wird benötigt | Ab wann |
| :--- | :--- | :--- | :--- | :--- |
| D.1 | Sprüche der acht Bots überarbeiten und freigeben ([SPRUECHE.md](SPRUECHE.md)); Figuren streichen oder tauschen ist erlaubt | **S**, **C** Entwurf (erledigt 10.12.2026) | – | jetzt |
| D.2 | Englische Sprüche von einem Muttersprachler gegenlesen lassen (Humor anpassen, nicht nur übersetzen) | **S + E** | Muttersprachler EN, wie Umsetzungsplan 5.2 | nach D.1 |
| D.3 | Namen des Modus festlegen: DE „Stammgast-Prüfung“, EN Vorschlag „Regulars' Exam“ | **S** | – | vor D.22 |
| D.4 | Platzhalter-Stimmen für alle 560 Aufnahmen (280 Sprüche in 2 Sprachen) mit Fish Audio erzeugen (Stimmdesign nach den Prompts in SPRUECHE.md), als Ogg nach den Vorgaben in [DATENFORMAT.md, 3](DATENFORMAT.md#3-audiodateien), Ablage zuerst in `/mnt/project-files/duel/platzhalter/`, nicht im Repo | **C**, **S** gibt die Kosten frei | Fish-Audio-Guthaben (vorher mit `get_credit_balance` prüfen und Kosten nennen) | nach D.1 |
| D.5 | **Duell-Test** zu zweit über Discord, ohne Spiel: Claude baut eine kleine Testseite (HTML wie `papiertest/karten.html`) mit Bot-Ziehung, Ruf, Gerücht, Nachhaken-Knopf und den Platzhalter-Stimmen; Karten wie im Papier-Test. Mindestens 3 Prüfungen, Arbeitsannahmen A1–A8 (Spezifikation 12) beobachten | **C** Testseite und Beobachtungsbogen, **S + E** Test | 1 Mitspieler, Discord | nach D.4 |
| D.6 | Ergebnisse aus D.5 einarbeiten: Zahlen in `duel.json`, Spezifikation und Sprüche anpassen | **C**, **S** entscheidet | Testbericht | nach D.5 |

## Daten und Werkzeuge

| # | Aufgabe | Wer | Was genau wird benötigt | Ab wann |
| :--- | :--- | :--- | :--- | :--- |
| D.7 | `game/data/duel/bots.json` und `duel.json` anlegen; `speech_tags` und `measures` in `tags.json`; `speech_tag`/`measure`/`min_count` an den 50 duelltauglichen Aufträgen; `"duel": false` an zwei Geheimzielen ([DATENFORMAT.md](DATENFORMAT.md)) | **C** | freigegebene Sprüche (D.1) | nach D.1 |
| D.8 | Linter: Prüfregeln 1–9 aus DATENFORMAT.md 2 in `tools/karten_linter.py` mit Tests in `tools/test_karten_linter.py`; `tools/karten_sprache.py` liest auch `bots.json`; `tools/karten_tabelle.py --bots` erzeugt die Lesefassung SPRUECHE.md | **C** | – | nach D.7 |

## Kern (`core/`, xUnit, mindestens 85 % Abdeckung)

| # | Aufgabe | Wer | Was genau wird benötigt | Ab wann |
| :--- | :--- | :--- | :--- | :--- |
| D.9 | Modus `Duel` in `MatchSettings` und `MatchEngine`: 2 Menschen, 4 oder 6 Runden, Türsteher abwechselnd, Bot-Spieler (`PlayerState.BotId`), Bot-Ziehung (Zoo nur Tiere, höchstens 2 Auftritte, nicht zweimal hintereinander), Ruf und Gerücht, Akte über `NightPlan` | **C** | `duel.json` | nach D.6 und D.7 |
| D.10 | Bot-Plädoyer: Spruchfolge deterministisch aus dem Seed (Spezifikation 6.3), Club-Varianten (`greet_formal`, kein `uses_du` im Seniorentanztee, `over` in der Raumstation, Flüstern des Codeworts im Geheimbund-Keller), Stream-Safe-Filter, Befehle `Probe`, `Interrupt`, `Cough`, `EndPlea` durch den Türsteher, Zeitgrenzen, `SpokenTags` und `PleaSeconds` | **C** | – | nach D.9 |
| D.11 | `OrderCheck` mit `speech_tag`, `measure` und `min_count`; Mensch bei Sprech-Regeln neutral; nur duelltaugliche Aufträge und Ziele ziehen; Joker gegen Bots (Vordrängeln, Identitätsdiebstahl) | **C** | – | nach D.10 |
| D.12 | `DuelScoring` nach Spezifikation 5.1, inklusive „Gefeuert!“ mit bleibendem Ärger-Abzug und Peak-Time | **C** | – | nach D.11 |
| D.13 | Netz: Schwärzung von Ruf, Gerücht und Spruchplan in `StateJson`, Ereignis `BotLine` mit Startzeit, Protokollversion +1, Host-Wechsel übernimmt Bots, Pause bis 60 s bei Verbindungsverlust | **C** | – | nach D.12 |
| D.14 | Tests: Regeln, Wertung (die Tabelle aus Spezifikation 5.2 als Test), Schwärzung, Determinismus; `SimpleBot` kann Duell spielen; Chaos-Bot-Lauf mit 2 Menschen über ENet in der CI | **C** | – | mit D.9–D.13 |

## Spiel (`game/src/`)

| # | Aufgabe | Wer | Was genau wird benötigt | Ab wann |
| :--- | :--- | :--- | :--- | :--- |
| D.15 | Lobby: Moduswahl, Rundenoption, nur bei genau 2 Menschen; nicht im öffentlichen Lobby-Browser | **C** | – | nach D.13 |
| D.16 | Bot-Avatare: Rolle und Props aus `roles.json`, Namensschild, „Schon wieder da“, Gesten (`wink`, `pat_arm`, `lean_in`, `bow`), Warte-Animation, Lip-Sync aus der Audiodatei | **C**, neue Gesten ggf. über Blockbench per Remote Control | Remote Control für Animationen | nach D.13 |
| D.17 | Audio: Bot-Stimmen auf dem Voice-Bus (Funkfilter, Pitch-Shift, Ringmodulator, Megafon-Ducking), Husten-Sabotage, Untertitel als Sprechblase in der Sprache des Clients, Ersatz bei fehlender Datei | **C** | Platzhalter aus D.4 | nach D.13 |
| D.18 | Oberfläche: Gerüchte-Zettel, Wett- und Husten-Knöpfe, Nachhaken und Weiter, Untertitel-Kurzfassung beim Urteil, „Was drinnen passierte“, Duell-Tafel, Spitznamen, Steam-Timeline-Markierung „Ärger im Club“, alle Texte in `texts.csv` | **C** | – | nach D.15 |
| D.19 | Headless-Spieltest `duel` in `tools/spieltests.sh` und `.ps1` (2 Instanzen, 4 Runden, alle fünf Clubs einmal) | **C** | – | nach D.18 |

## Aufnahmen und Veröffentlichung

| # | Aufgabe | Wer | Was genau wird benötigt | Ab wann |
| :--- | :--- | :--- | :--- | :--- |
| D.20 | Finale Stimmen: besetzen, aufnehmen, schneiden, auf −16 LUFS bringen; jede Datei in `docs/ASSETS.md`. **Bleiben KI-Stimmen**, kommt in `docs/KI-OFFENLEGUNG.md` (Fassung B) der Satz: DE „Die Stimmen der Bot-Gäste im Duell-Modus wurden mit einem KI-Sprachwerkzeug erzeugt.“ / EN „The voices of the bot guests in the two-player mode were generated with an AI voice tool.“ | **S + E**, **C** Schnitt und Pegel per Skript | Sprecher (8 Stimmen, 2 Sprachen) oder Entscheidung für KI-Stimmen; Mikrofon, ruhiger Raum | nach D.2, vor D.22 |
| D.21 | Probe über Steam mit 2 echten Konten (auch einer mit Gästelisten-Pass) | **S + E** | 2 Rechner, 2 Steam-Konten | nach D.19 |
| D.22 | Update veröffentlichen: Patch-Notes DE/EN, Store-Text „2–8 Spieler“, Clip mit einer Ärger-Enthüllung | **S**, **C** Texte | Steamworks | nach D.20 und D.21 |
| D.23 | Später: Sprüche für Hochzeitsfeier („verwandt mit dem Brautpaar“) und Superheldenbar („nutzlose Superkraft“) je Bot, dann beide Clubs in die Duell-Rotation | **C** Entwurf, **S**, **E** Aufnahme | – | nach D.22 |
| D.24 | Streamer-Modus im Duell: Publikumsliebling unter allen vier Gästen, Anzeige „Der Bot war lustiger“ | **C** | – | mit D.18 |

**Abnahme MD:** Zwei Menschen spielen über Steam eine Kurze Prüfung ohne Hänger; der Türsteher findet den Stammgast öfter als per Zufall; beide wollen eine zweite Prüfung. Chaos-Bot-Lauf und Spieltest `duel` laufen in der CI.

## Aufwand (grobe Schätzung)

| Block | Schätzung |
| :--- | :--- |
| D.1–D.6 Vorbereitung | 1 Woche, getaktet durch Sebastians Textarbeit und den Testabend |
| D.7–D.14 Daten und Kern | 1 Woche |
| D.15–D.19 Spiel | 1,5 Wochen |
| D.20 Aufnahmen | hängt an Sprechern; etwa 28 Minuten Audio. Mit KI-Stimmen 1–2 Tage, mit Menschen ein Abend pro Figur und Sprache |
| D.21–D.22 | wenige Tage |
