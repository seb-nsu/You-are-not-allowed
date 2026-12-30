# Papierspiel: Prüfung vom 30.12.2026

Geprüft wurde die Tischfassung (Regelheft `docs/cards/PAPIERSPIEL.md`, Generator `tools/papierspiel.py`, Kartendaten,
Druck-PDFs vom 24.12.) auf drei Fragen: Ergibt das Spiel Sinn, macht es Spaß, hat es noch Fehler. Maßstab für die Regeln
ist der Kern in `core/`. Frühere Prüfungen (11.12., 18.12., 23.12.) wurden erst danach abgeglichen; was dort erledigt
ist, steht hier nicht noch einmal.

Gespielt hat das Spiel am Tisch noch niemand. Zahlen zu Punkten und Merkmalen sind gerechnet, die Zeiten geschätzt.

## 1. Ergebnis

- **Sinn:** Der Ablauf trägt. Das Regelheft war aber auf dem Stand vom 11.12. und kannte die Entscheidungen vom 19.12.
  nicht. Behoben, siehe Abschnitt 2.
- **Spaß:** Rolle, Ausrede, Notfall-Stichworte und Geheimziel geben genug Stoff für ein Plädoyer. Am besten passt das
  Spiel für 5 bis 6 Personen. Zu dritt kippen vier Regeln (Abschnitt 4, Punkt B).
- **Fehler:** Kein Text ragt über eine Karte, kein Codewort steht in einem Kartentext, die Sprachprüfung meldet
  nichts. Die Fehler lagen in Regeln und Tests, nicht im Druckbild.

## 2. Behoben in diesem Pull Request

| Nr. | Fund | Änderung |
| :--- | :--- | :--- |
| 1 | Eigene Pflicht des Türstehers galt laut Heft als gebrochen, „auch wenn sonst niemand passt“. Der Kern sagt das Gegenteil (`FORMAT.md`, PROTOTYP Annahme 13). | Heft folgt dem Kern: erfüllt, wenn der Bann jeden Gast trifft. |
| 2 | Geheimziel einmal pro Partie tauschen (entschieden 19.12., `MatchEngine.SwapGoal`) fehlte am Tisch. | Regel ergänzt, Vermerk in der Notiz-Spalte. |
| 3 | „Jeder wartende Gast“ tippt: Unklar, ob auch tippt, wer schon geredet hat. Im Kern tippt jeder Gast außer dem Redner. | Heft sagt es ausdrücklich. |
| 4 | Urteil: „höchstens so viele“. Der Türsteher durfte also grundlos weniger reinlassen. Der Kern verlangt genau die Plätze, außer der Bann verhindert es. | Heft, Tabelle und Spielhilfe angepasst. |
| 5 | Petzen: Der Kern zieht pro Person und Runde höchstens einen Punkt ab. Das Heft schwieg. | Satz ergänzt. |
| 6 | Clubkarte Raumstation-Lounge druckte „Neuer Auftrag bei: Englisch-Verbot“. Dieses Zeichen trägt kein Auftrag. | Der Generator druckt nur Zeichen, die auf einem Auftrag stehen. |
| 7 | Auftrag `order.no_animal_sounds`: Pflicht „Mindestens ein Gast über 70 muss rein“. Seit 19.12. nennen Aufträge das Merkmal. | „Senioren zuerst: Einer von ihnen muss rein.“ (DE und EN), Beispiel in `SCHREIBEN.md` ebenso. |
| 8 | Rollenkarten druckten „Maske“, das Steam-Spiel und `tags.json` sagen „Maskiert“ (auch Helm, Visier, Bettlaken). | Papier sagt „Maskiert“. Ein Test vergleicht die Namen mit `texts.csv`. |
| 9 | Kartendetails fehlten im Heft: Pflichtfragen beim Stummfilm, Vorlesen im Techno-Bunker, „Over“ und Geheimziele, Vordrängeln nur unter Wartenden. | Ergänzt. |
| 10 | Die Papier-Tests bemerkten 3 von 16 absichtlichen Fehlern im Generator. | 13 neue Tests, jetzt 19 von 19. Zwei vergleichen Punkte, Redezeit und Plätze mit dem Kern. |
| 11 | Das Einpass-Skript markiert Texte, die nicht auf die Karte passen. Niemand las die Markierung. | `--pdf` meldet solche Karten mit Nummer. |

Die PDFs unter `papierspiel/` in den Projektdateien sind vom 24.12. und zeigen diese Änderungen noch nicht. Neu
erzeugen: `bash tools/portraits.sh`, dann `python3 tools/papierspiel.py --pdf`.

## 3. Gerechnet

**Punkte** (Modell mit den echten Karten, 60 000 Runden je Gruppengröße): Eine Runde an der Tür bringt 2,3 bis 2,9
Punkte, eine Runde als Gast im Schnitt 3,2 bis 4,5. Über die Nacht macht der Sitzplatz 2 bis 12 % der Summe aus. Am
größten ist der Unterschied zu dritt und in der Kurzen Nacht mit 6. Das frühere Problem „Türsteher-Runde ist nichts
wert“ ist damit klein. Wer zuhört, errät den Auftrag in 56 bis 71 % der Fälle statt in 33 %.

**Merkmale** (exakt über alle 331 Rollen und 60 Aufträge):

| Personen | Bann über Merkmal trifft niemanden | Pflicht über Merkmal hat keinen Kandidaten | Auftrag mit zwei Merkmal-Regeln ganz ohne Wirkung |
| :--- | :--- | :--- | :--- |
| 3 | 73 % | 76 % | 50 % |
| 4 | 64 % | 67 % | 37 % |
| 5 | 56 % | 59 % | 28 % |
| 6 | 49 % | 52 % | 21 % |
| 8 | 39 % | 41 % | 12 % |

**Dauer** (geschätzt, nicht gemessen): Allein die Plädoyers dauern bei 5 Personen 3:00 Minuten, bei 8 Personen 4:05.
„4 bis 6 Minuten je Runde mit Abrechnung“ ist ab 5 Personen nicht zu halten.

| Personen | Runde | Nacht |
| :--- | :--- | :--- |
| 3 | rund 6 Minuten | rund 18 Minuten |
| 4 | rund 8,5 Minuten | rund 33 Minuten |
| 5 | rund 9 Minuten | rund 45 Minuten |
| 6, Kurze Nacht | rund 10,5 Minuten | rund 53 Minuten |
| 8, Kurze Nacht | rund 12,5 Minuten | rund 63 Minuten |
| 8, Volle Nacht | rund 12,5 Minuten | rund 100 Minuten |

## 4. Entscheidungen vom 30.12.2026

Sebastian hat am 30.12.2026 für alle sieben Fragen die Empfehlung gewählt. Im Konzept stehen sie als E-20 bis E-22.

| | Frage | Entschieden | Umgesetzt |
| :--- | :--- | :--- | :--- |
| A | „Auftrag prüfen“ und „Beschwerde“ überschnitten sich. Die Beschwerde brauchte keinen Grund, und hatte nur noch ein Abgewiesener eine Karte, entschied er allein. | Ein Verfahren: Ein Abgewiesener legt seine Karte und nennt die Stelle, die anderen Gäste stimmen ab (E-21). | Regelheft, Beschwerde-Karte, Spielhilfe. Nur am Tisch, das Steam-Spiel bleibt bei E-04. |
| B | Zu dritt: Publikumsliebling immer Gleichstand, der Abgewiesene feuert den Türsteher allein. | „4 bis 8, am besten 5 bis 6“. Zu dritt ohne Beschwerde, der Türsteher kürt den Liebling (E-22). | Regelheft, Abschnitt „Zu dritt“. |
| C | Spieldauer „20 bis 30 Minuten“ stimmte nur für 3 bis 4. | Vorläufig „30 bis 60 Minuten“, beim ersten Test messen (E-22). | Regelheft; Messbogen in `docs/cards/TISCHTEST.md`. |
| D | Tipps und Beschwerde kosten die meiste Schreibarbeit. | Im ersten Test eine Partie mit Tipps und eine ohne spielen, danach entscheiden. | `TISCHTEST.md`. Die Regel ist unverändert. |
| E | In kleinen Runden griff der Auftrag oft nicht (Tabelle oben). | Auftrag nach den Rollen wählen, und nur einen, der am Tisch greift (E-20). | Kern (`OrderCheck.Applies`, `MatchEngine.StartRound`, auch für die zwei Aufträge zum Raten) und Regelheft. Der Startsatz behält je Club drei Aufträge nur über Gesagtes. |
| F | „Ich kenne den Chef“ (3 Karten) erzwingt eine Frage, die der Türsteher meist ohnehin stellt. | Wirkung verstärken, den Text schreibt Sebastian. | Drei Entwürfe in `TISCHTEST.md`. Die Karten sind unverändert. |
| G | Kleinigkeiten: `goal.use_his_name` spricht vom „Ablesen“. Wer die Zeit nimmt, redet auch selbst. Es gibt keine englische Druckfassung. Schlangen-Sabotage hat noch keine Karten. | Mit dem Tisch-Test sammeln. | Fragen in `TISCHTEST.md`. |

Nebenbei behoben: Das Konzept (6.2) sagte zur eigenen Pflicht des Türstehers noch das Gegenteil von `PROTOTYP.md`
Annahme 13. Und das Regelheft verwies auf „Ziele über Tipps“, die es seit dem 19.12. nicht mehr gibt.

Zu dritt bleibt offen: Der zweite Gast kann ein Geheimziel weiter allein ablehnen.

## 5. Werkzeuge der Spiele-Basis

Pfade unter `E:\Claude\Spiele-Basis\werkzeuge\`. Geprüft wurde, was sich auf Karten und Regelheft anwenden lässt.

| Werkzeug | Für das Papierspiel | Ergebnis |
| :--- | :--- | :--- |
| `pruefen/mutanten.py` | passt (Tabelle mit eigenem Befehl für Python-Tests) | 3 von 16, nach neuen Tests 19 von 19 |
| `sprachen/sprachpruefung.py` | passt für Regelheft und Tischtexte, die `karten_sprache.py` nicht liest | 118 Meldungen, alle Fehlalarm: Listenstriche und fette Begriffe aus Markdown, Spielbegriffe |
| Text-Einpassung (Idee aus TextFit, Bildbewertung „Text ist abgeschnitten“) | auf die Druckkarten übertragen | 734 Karten, keine ragt hinaus; Meldung jetzt in `--pdf` |
| `vorlagen/dokumente/game-brief.md`, Feld „Arten von Spaß“ | als Brille für Abschnitt 4, Punkt D | Auftritt, Gemeinschaft, Fantasie tragen; Rätseln kostet Buchführung |
| `vorlagen/dokumente/playtest-bericht.md` | für den ersten Tisch-Test | noch nicht gebraucht |
| `leistung.py`, `spieltests.py`, Bildvergleich, Telemetrie, Shader, Bausteine | passen nicht, sie brauchen ein laufendes Godot-Spiel | nicht eingesetzt |
| `pruefpaket.py` | schickt Material an fremde KI-Dienste | nicht eingesetzt, Sebastians Entscheidung |

Hinweis für die Spiele-Basis: `sprachpruefung.py` zählt bei Markdown-Dateien Listenstriche als Gedankenstriche und
fette Begriffe als Häufung. Für Regelhefte müsste es Markdown vorher entfernen.
