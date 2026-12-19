# Stammgast-Prüfung: das 2-Spieler-Duell

**Stand:** 10. Dezember 2026 · **Status:** Spezifikation, bereit zur Umsetzung · **Grundlage:** E-09 b (entschieden 10.12.2026): kommt als Update nach dem Start, Bots mit aufgenommenen Sprüchen

Dieses Dokument beschreibt den Modus so, dass er ohne weitere Designfragen gebaut werden kann. Was erst ein Test klären kann, steht als **Arbeitsannahme** im Text und gesammelt in [Abschnitt 12](#12-arbeitsannahmen-für-den-duell-test). Zahlen zum Feinjustieren liegen in `game/data/duel/duel.json` und nicht im Code.

Zugehörige Dateien:

- [SPRUECHE.md](SPRUECHE.md): die acht Bot-Gäste, alle Sprüche auf Englisch und Deutsch, Stimmvorschläge
- [DATENFORMAT.md](DATENFORMAT.md): `bots.json`, `duel.json`, Ergänzungen an Aufträgen und Geheimzielen, Audiodateien
- [AUFGABEN.md](AUFGABEN.md): Aufgabenliste D.1 bis D.24 im Stil des Umsetzungsplans

---

## Inhalt

1. [Idee in einem Satz](#1-idee-in-einem-satz)
2. [Das Problem, das der Modus lösen muss](#2-das-problem-das-der-modus-lösen-muss)
3. [Ablauf einer Prüfung](#3-ablauf-einer-prüfung)
4. [Ablauf einer Runde](#4-ablauf-einer-runde)
5. [Punkte](#5-punkte)
6. [Die Bot-Gäste](#6-die-bot-gäste)
7. [Aufträge, Geheimziele, Joker und Clubs im Duell](#7-aufträge-geheimziele-joker-und-clubs-im-duell)
8. [Oberfläche](#8-oberfläche)
9. [Netz, Zustand und Ausfälle](#9-netz-zustand-und-ausfälle)
10. [Audio](#10-audio)
11. [Was der Modus bewusst nicht hat](#11-was-der-modus-bewusst-nicht-hat)
12. [Arbeitsannahmen für den Duell-Test](#12-arbeitsannahmen-für-den-duell-test)

---

## 1. Idee in einem Satz

Zwei Freunde wechseln sich an der Tür ab: Einer ist Türsteher, der andere steht als einziger Mensch mit drei Bot-Gästen in der Schlange, und der Türsteher muss herausfinden, welcher Bot drinnen Ärger machen wird, während der Mensch ihn dabei nach Kräften in die Irre führen darf.

## 2. Das Problem, das der Modus lösen muss

Mit nur zwei Spielern ist jeder Punkt des einen ein relativer Verlust des anderen. Übernimmt man die Regeln des Hauptspiels unverändert, lohnt es sich für den Türsteher immer, den menschlichen Gast abzuweisen und zwei Bots reinzulassen. Dann ist das Plädoyer egal, und der Modus wäre nach einer Runde durchschaut.

Die Lösung: **Bots haben einen verborgenen Ruf.** In jeder Runde ist von den drei Bots genau einer ein **Stammgast** und zwei sind **Ärger**. Wer Ärger reinlässt, verliert deutlich Punkte. Der Türsteher muss also zuhören und die Hinweise in den Sprüchen der Bots deuten. Der menschliche Gast kennt über ein **Gerücht** den Ruf eines Bots und darf die Wahrheit sagen oder lügen. Die Rechnung in [5.2](#52-warum-die-zahlen-so-sind) zeigt, dass sich der Türsteher dann am besten für „Mensch plus Stammgast“ entscheidet, wenn er den Stammgast findet. Damit lohnt sich das Plädoyer wieder.

## 3. Ablauf einer Prüfung

| Punkt | Regel |
| :--- | :--- |
| Spieler | genau 2 Menschen, dazu 3 Bot-Gäste pro Runde |
| Start | Der Modus erscheint in der Lobby, sobald genau 2 Menschen drin sind. Der Host wählt „Stammgast-Prüfung“ statt „Partie“. Ab dem dritten Menschen ist er ausgegraut |
| Rundenzahl | **4** (Standard, „Kurze Prüfung“, etwa 14 Minuten) oder **6** („Lange Prüfung“, etwa 21 Minuten), Lobby-Option |
| Türsteher | abwechselnd; wer anfängt, lost das Spiel. Bots sind nie Türsteher |
| Akte | wie im Hauptspiel über `NightPlan`: 4 Runden = W W P A, 6 Runden = W W W P P A. Bei 4 Runden ist der Startspieler in der Peak-Time Türsteher und in der Afterhour Gast, der andere umgekehrt. Bei 6 Runden ist jeder in einer Peak-Time-Runde Türsteher |
| Clubs | wechseln jede Runde (E-05 a) durch die fünf Startclubs (E-07); den Startclub wählt der VIP der letzten Prüfung, sonst das Los |
| Ende | Wer mehr Punkte hat, ist VIP und „Stammgast“. Bei Gleichstand sind beide VIP |
| Karriere | Erfahrung nach derselben Formel wie im Hauptspiel (`core/Progress/Career.cs`), Ergebniskarte wie gewohnt |

**Zeitbudget einer Runde** (Arbeitsannahme): Draft 20 s, Aufstellung 10 s, Plädoyer des Menschen 60 s, drei Bot-Plädoyers zu je höchstens 30 s, Urteil 5 s, Enthüllung und Abrechnung 30 s. Das ergibt höchstens 3:35 Minuten, im Mittel etwa 3:20.

## 4. Ablauf einer Runde

Die Runde folgt den fünf Phasen des Hauptspiels (`RoundPhase`). Abweichungen sind fett.

### 4.1 Karten-Draft (20 s)

- Der Mensch in der Schlange bekommt wie im Hauptspiel eine Rollenkarte, wählt 1 aus 2 Ausreden und zieht ein Geheimziel (nur duelltaugliche, siehe [7.2](#72-geheimziele)). In der Afterhour zieht er zusätzlich eine Chaos-Karte.
- Der Türsteher zieht einen **duelltauglichen** Auftrag (siehe [7.1](#71-aufträge)).
- **Der Host zieht drei Bots** aus den acht Bot-Gästen ([SPRUECHE.md](SPRUECHE.md)). Im Zoo nur aus den vier Tier-Bots. Ein Bot kommt höchstens zweimal pro Prüfung vor und nie in zwei Runden direkt hintereinander, solange das aufgeht.
- **Der Host verteilt den Ruf:** ein Bot ist Stammgast, zwei sind Ärger (Zahlen aus `duel.json`).
- **Gerücht:** Der Mensch in der Schlange erfährt den Ruf **eines** zufälligen Bots, zum Beispiel „Psst: Rocco hat Ärger im Gepäck.“ oder „Psst: Grete ist hier Stammgast.“ Das Gerücht stimmt immer. Der Türsteher sieht nicht, über wen es geht.

### 4.2 Aufstellung (10 s)

- Die vier Gäste stellen sich in zufälliger Reihenfolge auf. Der Mensch kann auf jedem Platz stehen.
- Über jedem Bot steht sein Name, darunter seine Rollenkarte. Ein Bot, der in dieser Prüfung schon einmal da war, trägt ein kleines „Schon wieder da“-Schild.
- Das Neonschild zeigt die Club-Regel wie im Hauptspiel.

### 4.3 Plädoyers

**Der Mensch** spricht wie im Hauptspiel, **60 s**. Der Türsteher darf unterbrechen, in der Peak-Time mit Megafon.

**Ein Bot** spielt sein Plädoyer als Folge vorher aufgenommener Sprüche ab (Ablauf in [6.3](#63-ablauf-eines-bot-plädoyers)). Während ein Bot spricht, kann:

- **der Türsteher** einmal pro Bot **„Nachhaken“** drücken. Der Bot antwortet mit einem zweiten Hinweis auf seinen Ruf. Nachhaken zählt als „Frage gestellt“ (für Aufträge wie „Frag jemanden was und lass ihn danach rein“).
- **der Türsteher** einfach reden. Erkennt das Spiel mindestens 0,8 s Sprache am Mikro des Türstehers, während der Bot gerade nicht spricht, antwortet der Bot mit einer Reaktion (höchstens zwei pro Plädoyer).
- **der Mensch in der Schlange** eine **Live-Wette** auf diesen Bot abgeben (*Kommt rein* / *Fliegt raus*). Der Türsteher sieht die Wetten erst beim Urteil.
- **der Mensch in der Schlange** seine **Schlangen-Sabotage** zünden (einmal pro Runde): **„Hüsteln“**. Der nächste oder gerade laufende Spruch des Bots geht in einem Hustenanfall unter, im Untertitel steht nur „*hust hust*“. Wer den Moment trifft, verdeckt einen Hinweis. Der Türsteher kann mit Nachhaken einen zweiten Hinweis holen, wenn er das noch nicht getan hat.

Das Plädoyer eines Bots endet, wenn der Türsteher „Weiter“ drückt, nach 4 s Stille nach dem letzten Spruch oder spätestens nach 30 s.

### 4.4 Urteil (5 s Zeitlupe)

Der Türsteher lässt **2 von 4** Gästen rein, wie im Hauptspiel bei 5–6 Spielern (vier Gäste). Nach 30 s ohne Wahl entscheidet das Los. Der Codewort-Einlass im Geheimbund-Keller kommt zusätzlich (E-06 a).

### 4.5 Enthüllung und Abrechnung (30 s)

Reihenfolge auf dem Bildschirm:

1. **Was drinnen passierte:** Für jeden eingelassenen Bot erscheint eine kurze Karte. Stammgast: goldener Stempel „STAMMGAST“ und ein Satz wie „Hat den ganzen Abend Gläser eingesammelt. Ungefragt.“ Ärger: roter Stempel „ÄRGER“, Blaulicht-Sound und ein Satz wie „Hat die Nebelmaschine leergetrunken.“ Dazu eine Steam-Timeline-Markierung „Ärger im Club“.
2. **Auftrag raten:** Ist der Mensch abgewiesen worden, wählt er aus 3 Vorschlägen den vermuteten Auftrag. Ist er drin, entfällt das Raten.
3. **Auftrag aufgedeckt:** Das Spiel zeigt Bann- und Pflicht-Regel und prüft sie selbst (siehe [7.1](#71-aufträge)). Es gibt keine Gästelisten-Beschwerde, weil im Duell keine Regel von der Gruppe geprüft werden muss.
4. **Geheimziel:** Der Türsteher bestätigt oder verneint das Geheimziel des Menschen (Ehrenwort, siehe [12](#12-arbeitsannahmen-für-den-duell-test)). Automatisch prüfbare Ziele wie „Sorg dafür, dass dein Hintermann abgewiesen wird“ prüft das Spiel.
5. **Ruf aller Bots aufgedeckt:** Jetzt sieht der Türsteher auch, wer abgewiesen wurde und was er gewesen wäre, und welches Gerücht der Mensch kannte.
6. **Punkte**, dann wechselt die Tür.

## 5. Punkte

### 5.1 Tabelle

| Ereignis | Wer | Punkte |
| :--- | :--- | :--- |
| Mensch kommt rein | Gast | **+3** |
| Geheimziel erfüllt | Gast | **+2** |
| Abgewiesen und Auftrag richtig geraten | Gast | **+1** |
| Richtige Live-Wette auf einen Bot | Gast | **+1** je Wette (höchstens 3 pro Runde) |
| Auftrag eingehalten und nicht erraten | Türsteher | **+2** |
| **Stammgast-Bot eingelassen** | Türsteher | **+1** |
| **Ärger-Bot eingelassen** | Türsteher | **−4** je Bot |
| Bestechungs-Joker des Menschen (wenn eingelassen) | Türsteher | **+1** |
| „Gefeuert!“ (Auftrag verletzt) | Türsteher | 0 Türsteher-Punkte dieser Runde (Auftrag, Stammgast, Bestechung). **Der Ärger-Abzug bleibt**, sonst wäre Gefeuertwerden ein Ausweg. Praktikanten-Weste in der nächsten eigenen Türsteher-Runde |
| Petz-Button (Club-Regel) | wer gemeldet wird | **−1**; nur Menschen können gemeldet werden, Bots halten Club-Regeln immer ein |
| Peak-Time | beide | alle Punkte der Runde doppelt, auch der Ärger-Abzug (E-03 a) |
| Publikumsliebling | Gast | **+1**, nur im Streamer-Modus (Twitch-Chat wählt unter allen vier Gästen). Gewinnt ein Bot, erscheint „Der Bot war lustiger“ und niemand bekommt den Punkt |

### 5.2 Warum die Zahlen so sind

Der Türsteher lässt 2 von 4 rein: den Menschen (H), den Stammgast (S) und zwei Ärger-Bots (Ä). Gerechnet ist der Punkteabstand aus Sicht des Türstehers, ohne Auftrag, Ziel und Wetten:

| Wahl | Türsteher | Gast | Abstand für den Türsteher |
| :--- | :--- | :--- | :--- |
| H + S | +1 | +3 | **−2** (beste Wahl) |
| S + Ä | +1 − 4 = −3 | 0 | −3 |
| H + Ä | −4 | +3 | −7 |
| Ä + Ä | −8 | 0 | −8 |

- Findet der Türsteher den Stammgast, lohnt es sich, den Menschen mit reinzulassen. Damit hat der Mensch einen Grund, gut zu plädieren, und der Türsteher einen Grund, ihm zuzuhören.
- Für den Gast ist jeder Fehlgriff des Türstehers gut. Er hat also einen Grund zu lügen („Rocco ist ein Schatz, den kenn ich“). Der Türsteher hat einen Grund, dem Gerücht nur zu glauben, wenn die Hinweise der Bots dazu passen. Das ist das Bluffspiel des Modus.
- Mit nur **einem** Ärger-Bot würde der Türsteher wieder beide Bots ohne Ärger nehmen und den Menschen abweisen. Deshalb sind es zwei.
- **Bei Unsicherheit** (ChatGPT-Prüfung 18.12.2026): Ein Bot, der mit Wahrscheinlichkeit p Stammgast ist, bringt dem Türsteher im Schnitt 5p − 4 Punkte Abstand, der Mensch −3. Schon ab p > 20 % ist dieser Bot für sich genommen besser als der Mensch; bei drei gleich wahrscheinlichen Bots stehen zwei zufällige Bots (−4,67) vor Mensch plus zufälligem Bot (−5,33). Der Mensch ist also nicht von selbst die sichere Wahl. Seine eigentliche Aufgabe ist, den falschen Bot glaubwürdig zu empfehlen, und das soll die Oberfläche ihm sagen. Die Zahlen bleiben bis zum Duell-Test, gemessen wird, wie oft der Mensch reinkommt.
- Bleibt der Abstand zwischen „H + S“ und „S + Ä“ im Test zu knapp, ist die erste Stellschraube der Ärger-Abzug (−4 auf −5), danach der Stammgast-Bonus (+1 auf +2 macht beide Wahlen gleich gut und ist deshalb nicht empfohlen).

## 6. Die Bot-Gäste

### 6.1 Feste Besetzung

Es gibt **acht feste Bot-Figuren** mit Namen, fester Rollenkarte aus `roles.json` (damit Props, Körper und Tags stimmen), eigener Stimme und eigenen Sprüchen. Feste Figuren statt zufälliger Rollen haben drei Gründe: Die Sprüche passen zur Figur, Spieler lernen die Figuren kennen (und ihre Hinweise), und Clips mit wiederkehrenden Figuren sind wiedererkennbar. Die Liste steht in [SPRUECHE.md](SPRUECHE.md).

Vier Bots sind Tiere (für den Zoo), die übrigen decken weitere Tags ab (Senior, Brille, Übernatürlich, Sport, Uniform, Adel, Hut, schick), damit Bann- und Pflicht-Regeln über Tags auch bei Bots greifen.

### 6.2 Ruf und Hinweise

- Der Ruf (Stammgast oder Ärger) gilt **nur für eine Runde** und wird jede Runde neu gelost. Jede Figur braucht deshalb Sprüche für beide Fälle.
- **Hinweis-Sprüche** kommen in Paaren: Zu jedem Ärger-Hinweis gibt es einen Stammgast-Hinweis mit gleichem Aufbau, der nur an einer Stelle kippt. Beispiel: „Ich hab nur eine ganz kleine Wunderkerze dabei. Für drinnen.“ gegen „Ich hab nur eine ganz kleine Karte dabei. Für den DJ.“
- **Ärger-Motive** sind für alle Figuren dieselben sechs, damit erfahrene Spieler sie lernen können: **Feuer und Funken**, **etwas verschütten oder kippen**, **ein Tier oder Lebewesen mitbringen**, **eine alte Rechnung begleichen**, **etwas mitnehmen, das nicht ihm gehört**, **Lautstärke**. Stammgast-Hinweise zeigen Rücksicht, Ordnung, Bekanntschaft mit dem Personal oder Ruhe.
- Hinweise sollen auffallen, wenn man zuhört, aber nicht schreien. Ob sie zu leicht oder zu schwer sind, klärt der Duell-Test (D.5).
- **Gegen Auswendiglernen:** 6 Hinweis-Paare und 3 Nachhak-Paare pro Bot, und pro Prüfung sind nur 2 der 6 Hinweis-Paare im Spiel. Wer einen Satz schon kennt, hat einen Vorteil; wer zuhört, erkennt die Motive auch in neuen Sätzen.

### 6.3 Ablauf eines Bot-Plädoyers

Der Host stellt das Plädoyer beim Draft zusammen (deterministisch aus dem Seed) und spielt es dann Spruch für Spruch ab:

| Schritt | Spruchart (`slot`) | Auswahl | Pause danach |
| :--- | :--- | :--- | :--- |
| 1 | `greet` (in der Zweitbegegnung `again`, im Seniorentanztee `greet_formal`) | 1 aus 3 | 0,6 s |
| 2 | `excuse` | 1 aus 4 | 0,8 s |
| 3 | `tell` | Der Bot hat 6 Hinweis-Paare. Pro Prüfung zieht der Host je Bot 2 davon; pro Plädoyer spielt er aus einem dieser beiden Paare die Hälfte, die zum Ruf passt | 0,8 s |
| auf Knopfdruck | `probe` (Nachhaken) | 1 aus 3 Nachhak-Paaren, die zum Ruf passende Hälfte | 0,8 s |
| auf Sprache des Türstehers | `react` | zufällig aus 5, ohne Wiederholung im selben Plädoyer, höchstens 2 | 0,6 s |
| nach dem Urteil | `admitted` bzw. `rejected` | fest | – |

- Spricht der Türsteher, während ein Bot spricht, spricht der Bot zu Ende und antwortet danach mit `react`.
- Nachhaken während eines Spruchs wird gemerkt und nach dem laufenden Spruch abgespielt.
- In der Raumstation-Lounge hängt der Bot an jeden Spruch sein `over` an.
- Im Seniorentanztee überspringt die Auswahl Sprüche mit dem Sprech-Tag `uses_du`.
- Ist der Stream-Safe-Schalter an, werden Sprüche mit `stream_safe: false` übersprungen. Jede Spruchart hat mindestens eine stream-sichere Variante (prüft der Linter).
- Während der Bot wartet, spielt er seine Warte-Animation (Fuß wippen, auf die Uhr sehen, je Figur in `bots.json`).

### 6.4 Sprech-Tags

Jeder Spruch trägt **Sprech-Tags**: was in ihm passiert, zum Beispiel `asks_question`, `uses_sie`, `mentions_animal`, `says_number`. Das Spiel merkt sich pro Bot, welche Tags in seinem Plädoyer gespielt wurden, und prüft damit Gruppen-Regeln der Aufträge automatisch ([7.1](#71-aufträge)). Die erlaubten Tags stehen in `tags.json` unter `speech_tags` ([DATENFORMAT.md](DATENFORMAT.md)).

Regeln für Autoren:

- Ein Tag muss **in beiden Sprachen** stimmen. Wenn „Danke“ im Deutschen steht, steht „thanks“ auch im Englischen.
- Hinweis-Paare (Ärger und Stammgast) tragen **dieselben** Sprech-Tags, sonst verrät ein Auftrag den Ruf.
- Ein Spruch, der in einer Sprache einen Tag hätte und in der anderen nicht (etwa ein englisches Wort im deutschen Text), wird umgeschrieben.

## 7. Aufträge, Geheimziele, Joker und Clubs im Duell

### 7.1 Aufträge

Ein Auftrag ist **duelltauglich**, wenn jede seiner Regeln

- über ein Rollen-Tag geprüft wird (`check: tag`, wie bisher), oder
- über ein **Sprech-Tag** (`speech_tag`) geprüft werden kann, oder
- über einen **gemessenen Wert** (`measure`): erster in der Schlange, Plädoyer kürzer als 10 s, vom Türsteher angefragt (Nachhaken).

Aufträge mit Regeln, die nur ein Mensch beurteilen kann („bringt dich hörbar zum Lachen“, „überrascht dich“), kommen im Duell nicht vor. Die Zuordnung aller 60 Aufträge steht in [DATENFORMAT.md, Abschnitt 4](DATENFORMAT.md#4-zuordnung-der-60-aufträge). Es bleiben **49 duelltaugliche Aufträge**. Ein Auftrag, dessen Sprech-Tag kein Bot-Spruch trägt, kommt nicht vor, weil er nie greifen würde.

**Wie Regeln im Duell gelten:**

| Regelart | Bots | Mensch in der Schlange |
| :--- | :--- | :--- |
| `tag` (Rollen-Tag) | wie im Hauptspiel | wie im Hauptspiel |
| `measure` | gemessen | gemessen (Platz, Plädoyerdauer und ob der Türsteher dazwischen geredet hat, kennt das Spiel auch beim Menschen); nur `single_sentence` bleibt neutral |
| `speech_tag` | aus den gespielten Sprüchen | **zählt weder als Verstoß noch als Erfüllung** |

Der Mensch ist bei Sprech-Regeln neutral, weil sonst einer der beiden über die eigenen Punkte urteilen müsste. Der Türsteher prüft nicht sich selbst, und der Gast hätte einen Grund, falsch zu melden. Folge: Eine Pflicht-Regel über Gesagtes kann nur ein Bot erfüllen. Steht kein passender Bot in der Schlange, gilt sie wie im Hauptspiel als erfüllt.

`OrderCheck` bekommt dafür pro Gast die Menge seiner gespielten Sprech-Tags und Messwerte. Eine Regel mit `min_count` (etwa „Duzt dich jemand zweimal“) zählt Vorkommen.

### 7.2 Geheimziele

Alle Geheimziele gelten, bis auf zwei: `goal.make_queue_laugh` setzt wartende Mitspieler voraus, `goal.sink_the_next` verlangt ein Alibi, das nur Menschen beurteilen können. Beide bekommen `"duel": false`. Bots als „Vordermann“, „Hintermann“ oder „jemand in der Schlange“ sind ausdrücklich gemeint.

### 7.3 Joker und Chaos-Karten

- Der Mensch hat wie im Hauptspiel einen Joker pro Prüfung und zieht in der Afterhour eine Chaos-Karte.
- **Vordrängeln:** tauscht den Platz mit einem Bot.
- **Identitätsdiebstahl:** Nur zündbar, solange der Bot vor ihm spricht. Der Mensch übernimmt Rolle und Ausrede des Bots vor ihm, der Bot bekommt die Rolle des Menschen (Props wechseln, Rollen-Tags auch). Die Sprüche des Bots bleiben, was gewollt komisch ist. Der Ruf bleibt beim Bot.
- **Ich kenne den Chef, Razzia, Stummfilm-Fluch, Bestechung, Zeitlupe:** wie im Hauptspiel.
- **Zweite Chance:** Der Gast legt nach dem Urteil einen Satz nach, der Türsteher (ein Mensch) hört ihn wie ein Plädoyer und urteilt neu.
- Bots spielen keine Joker.

### 7.4 Clubs

| Club | Im Duell |
| :--- | :--- |
| Techno-Bunker | Wortzähler für den Türsteher wie im Hauptspiel. Bots sind nicht betroffen |
| Seniorentanztee | Bots begrüßen mit `greet_formal` und überspringen Sprüche mit `uses_du`. Der Mensch kann gemeldet werden |
| Raumstation-Lounge | Funkfilter auch auf Bot-Stimmen, jeder Bot-Spruch endet mit seinem `over` |
| Zoo nach Feierabend | nur die vier Tier-Bots, Pitch-Shift auch auf Bot-Stimmen, der Mensch bekommt eine Tier-Rolle |
| Geheimbund-Keller | Der Eingeweihte wird unter allen vier Gästen gelost. Ist es ein Bot, flüstert er das Codewort (Flüster-Geräusch, Untertitel „… *Codewort* …“, kein eigener Spruch nötig). Der Türsteher bestätigt wie gewohnt. Ein eingelassener Codewort-Bot bringt seinen Ruf mit, auch wenn er Ärger ist |
| Hochzeitsfeier, Superheldenbar | erst mit D.23 (eigene Sprüche je Bot nötig), bis dahin nicht in der Duell-Rotation |
| Kindergeburtstag | nicht im Duell; aufgenommene Sprüche lassen sich nicht auf drei Silben kürzen |

## 8. Oberfläche

### 8.1 Lobby

- Moduswahl „Partie“ / „Stammgast-Prüfung“; die Prüfung nur bei genau 2 Menschen anklickbar, mit Hinweis „Nur zu zweit“.
- Option „Kurze Prüfung (4 Runden)“ / „Lange Prüfung (6 Runden)“.
- Öffentliche Lobbys bieten den Modus zunächst nicht an (Arbeitsannahme; Duelle unter Fremden sind kein Ziel).
- Der Gästelisten-Pass gilt auch hier: Wer nur die Demo hat, kann mitspielen.

### 8.2 Als Gast

- Eigene Karten wie im Hauptspiel, dazu die **Gerüchte-Karte** (zerknitterter Zettel, Text nur für den Gast).
- Unter jedem Bot, während er spricht: Knöpfe *Kommt rein* / *Fliegt raus* und das Husten-Symbol für die Sabotage.
- Untertitel jedes Bot-Spruchs in einer Sprechblase über dem Bot.

### 8.3 Als Türsteher

- Auftrag wie gewohnt.
- Während ein Bot spricht: **„Nachhaken“** (einmal pro Bot, danach ausgegraut) und **„Weiter“**.
- Beim Urteil zeigt jede Gast-Karte die bisher gehörten Untertitel des Bots in Kurzform, damit niemand mitschreiben muss.

### 8.4 Enthüllung und Ende

- „Was drinnen passierte“-Karten wie in [4.5](#45-enthüllung-und-abrechnung-30-s).
- Duell-Tafel: zwei Spalten, Punkte pro Runde, Symbole für Stammgast und Ärger.
- Ergebniskarte wie im Hauptspiel; zusätzliche Spitznamen „Bot-Flüsterer“ (hat als Türsteher jeden Stammgast gefunden) und „Ärger-Magnet“ (hat die meisten Ärger-Bots reingelassen).

### 8.5 Texte

Alle neuen Oberflächentexte kommen mit Schlüssel `DUEL_…` nach `game/locale/texts.csv` (DE und EN). Die Liste der Schlüssel steht in [DATENFORMAT.md, Abschnitt 6](DATENFORMAT.md#6-oberflächentexte).

## 9. Netz, Zustand und Ausfälle

- **Bots laufen beim Host** (wie die Testbots heute). Der Host entscheidet alles: Bot-Auswahl, Ruf, Gerücht, Spruchfolge, Reaktionen.
- **Ton wird nicht übertragen.** Der Host schickt nur ein Ereignis `BotLine(botId, lineId, startAt)`; jeder Client spielt die Datei aus seinem eigenen Spiel ab, **in seiner eigenen Sprache**, mit Untertitel. Das geht, weil Sprech-Tags in beiden Sprachen gleich sein müssen.
- **Geschwärzter Zustand:** Ruf aller Bots und das Gerücht sind bis zur Enthüllung geheim. Das Gerücht sieht nur der Gast. `StateJson` bekommt dafür die Felder aus [DATENFORMAT.md, Abschnitt 5](DATENFORMAT.md#5-zustand-und-befehle).
- **Neue Befehle:** `Probe` (Türsteher hakt beim aktuellen Bot nach), `Interrupt` (Client des Türstehers meldet erkannte Sprache), `Cough` (Gast hustet beim aktuellen Bot). „Weiter“ ist das bestehende `EndPlea`, das im Duell auch der Türsteher für Bots schicken darf. Bestehende Befehle (`PlaceBet`, `PlayCard`, `ConfirmCodeword`, `Admit`, `GuessOrder`, `VoteGoal`, `ReportClubRule`) bleiben.
- **Ausfälle:** Verliert ein Mensch die Verbindung, pausiert die Prüfung bis zu 60 s („Auf Toilette“). Kommt er nicht zurück, endet sie ohne Wertung und ohne Erfahrungspunkte. Geht der Host, übernimmt der andere und mit ihm die Bots, weil ihr Zustand vollständig im gespiegelten State steht. Die heutige Regel „Bots stehen nach Host-Wechsel als Auf Toilette da“ gilt im Duell nicht.
- **Protokollversion** steigt um 1.

## 10. Audio

- **Aufnahmen:** pro Bot und Sprache ein Ordner, eine Datei pro Spruch, Namen und Pegel in [DATENFORMAT.md, Abschnitt 3](DATENFORMAT.md#3-audiodateien).
- **Lip-Sync:** Der Kiefer des Bots folgt der Lautstärke der Datei, genauso wie bei Spielerstimmen.
- **Effekte:** Bot-Stimmen laufen über denselben Bus wie Spielerstimmen, damit Funkfilter, Pitch-Shift und Megafon-Ducking automatisch greifen. Der Roboter bekommt zusätzlich einen leichten Ringmodulator (in `bots.json` unter `voice.effect`).
- **Husten-Sabotage:** eigener Husten-Sound über dem Bot-Spruch, Bot-Spruch auf −18 dB.
- **Wer spricht ein?** Siehe Stimmvorschläge in [SPRUECHE.md](SPRUECHE.md). Empfehlung: Platzhalter mit KI-Stimmen (Fish Audio) für Test und Entwicklung, finale Aufnahmen von Menschen. Bleiben KI-Stimmen im fertigen Spiel, muss das auf Steam offengelegt werden ([KI-OFFENLEGUNG.md](../KI-OFFENLEGUNG.md)).

## 11. Was der Modus bewusst nicht hat

- **Keine Sprachausgabe zur Laufzeit** (E-09 b) und keine KI, die zur Laufzeit Sprüche erzeugt. Damit bleibt „live erzeugt“ im Steam-Formular leer.
- **Keine Spracherkennung.** Der Türsteher wird nur über Lautstärke erkannt, nicht über Inhalt.
- **Keine Gästelisten-Beschwerde**, weil alle Regeln automatisch geprüft werden.
- **Kein Publikumsliebling ohne Stream**, weil nur eine Person abstimmen könnte.
- **Keine Bots im Hauptspiel.** Die Bot-Gäste gibt es nur im Duell (spätere Idee: Lücken in kleinen Lobbys füllen, nicht Teil dieses Updates).

## 12. Arbeitsannahmen für den Duell-Test

| # | Annahme | Was der Test zeigen soll |
| :--- | :--- | :--- |
| A1 | 1 Stammgast, 2 Ärger pro Runde; +1 und −4 | Lässt der Türsteher den Menschen öfter rein als nie? Ziel: in 40–70 % der Runden |
| A2 | Gerücht über genau einen Bot | Wird gelogen? Glaubt der Türsteher? Wenn nie gelogen wird, Gerücht weglassen oder auf zwei Bots erweitern |
| A3 | Hinweise in Paaren, sechs feste Motive | Findet der Türsteher den Stammgast öfter als per Zufall (33 %)? Ziel nach zwei Prüfungen: über 55 % |
| A4 | Geheimziel per Ehrenwort des Türstehers | Wird aus Taktik verneint? Wenn ja: Ziele im Duell nur noch automatisch prüfbare oder per Los bei Uneinigkeit |
| A5 | Mensch neutral bei Sprech-Regeln | Fühlt sich das fair an, oder vermisst der Türsteher Regeln, die den Menschen treffen? |
| A6 | 4 Runden, etwa 14 Minuten | Wollen beide direkt eine zweite Prüfung? |
| A7 | Bot-Plädoyer höchstens 30 s | Langweilt das Warten auf Bots? Notfalls Begrüßung weglassen |
| A8 | Husten-Sabotage | Zu stark, wenn sie den einzigen Hinweis schluckt? Notfalls Untertitel trotzdem zeigen |
