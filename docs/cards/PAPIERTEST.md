# Papier-Test über Discord: Bogen für die Spielleitung

Umsetzungsplan 0P.3 und 0P.4. Ziel: in 30 Minuten mit 4 bis 5 Leuten herausfinden, ob das Grundspiel trägt. Die Kartentexte sind Entwürfe (0P.2); was beim Spielen hakt, direkt auf diesem Bogen notieren.

## Vorbereitung

1. Partie austeilen: `python3 tools/karten_druck.py --spieler 5 --seed 1 --namen "Anna,Ben,Cem,Dana,Eli"`. Das schreibt `build/papiertest/partie-5-1.md` (wer welche Karten bekommt, Runde für Runde) und `build/papiertest/karten.html` (alle Karten zum Ausdrucken, 3×3 pro A4-Seite, im Browser mit Strg+P).
2. Zum Lesen und Überarbeiten der Texte gibt es zusätzlich `tools/karten_tabelle.py` (Lesefassung oder CSV).
3. Die Spielleitung spielt am besten nicht mit, weil sie alle geheimen Karten sieht. Spielt sie doch mit, liest sie nur die eigene Zeile und lässt jemand anderen die Lösung prüfen.
4. Vor jeder Runde die Zeilen „An …“ per Direktnachricht verschicken. Rolle und gewählte Ausrede sind offen, Geheimziel und Auftrag bleiben geheim.
5. Einen Timer bereithalten (Handy reicht) und eine Punkteliste (Tabelle unten).

## Eine Partie

- So viele Runden wie Spieler, jeder ist einmal Türsteher. Ab 6 Spielern höchstens 5 Runden („Kurze Nacht“, E-01).
- Akte: Die letzte Runde ist die Afterhour. Davor kommt die Peak-Time mit ⌊(N−1)/2⌋ Runden, der Rest ist Warm-up. Bei 5 Spielern also Warm-up, Warm-up, Peak, Peak, Afterhour.
- Der Club wechselt jede Runde unter den 5 Start-Clubs (E-05, E-07). Sein Neonschild gilt für alle. Aufträge, die nicht zum Club passen, teilt das Skript dort nicht aus.
- Jeder hat zu Beginn einen Joker und zündet ihn einmal pro Partie. In der Afterhour bekommt jeder Gast zusätzlich eine Chaos-Karte nur für diese Runde.

## Eine Runde

| Phase | Zeit | Was passiert |
| :--- | :--- | :--- |
| 1. Karten | 20 s | Gäste wählen 1 von 2 Ausreden und sagen sie laut an, zusammen mit ihrer Rolle. |
| 2. Aufstellung | 10 s | Spielleitung liest Club und Reihenfolge der Schlange vor. |
| 3. Plädoyers | pro Gast 60 s (3 bis 4 Spieler), 45 s (5 bis 6), 35 s (7 bis 8) | Der vorderste Gast redet, der Türsteher darf unterbrechen und fragen. Alle anderen Gäste schreiben der Spielleitung ihre Live-Wette: rein oder raus. |
| 4. Urteil | 5 s | Der Türsteher nennt, wen er reinlässt: 1 Gast bei 3 bis 4 Spielern, sonst 2. |
| 5. Abrechnung | 15 s (im Test eher 1 bis 2 Minuten) | Abgewiesene Gäste tippen auf einen der 3 Aufträge. Dann Auftrag aufdecken, Geheimziele bestätigen, Beschwerde, Punkte. |

## Der Auftrag des Türstehers

- Er hat immer eine Bann-Regel und eine Pflicht-Regel.
- Regeln über die Rolle (Tier, Hut, Brille, Uniform und weitere Tags aus `game/data/decks/tags.json`) prüft die Spielleitung anhand der Rollenkarten. Die Tags stehen klein unten auf jeder Rollenkarte.
- Regeln über Gesagtes („Niemand, der bitte sagt“) prüft die Gruppe nach dem Aufdecken.
- Gab es keinen Gast, auf den die Pflicht-Regel passt, gilt sie als erfüllt.
- Bricht der Türsteher eine Regel: „Gefeuert!“, 0 Türsteher-Punkte in dieser Runde.
- **Gästelisten-Beschwerde (E-04, Testregel):** Die abgewiesenen Gäste stimmen ab. Mit Mehrheit gilt eine Gruppen-Regel als gebrochen, und das löst „Gefeuert!“ aus. Keine zusätzliche −1.

## Punkte

| Ereignis | Punkte |
| :--- | :--- |
| Gast kommt rein | +3 |
| Geheimziel erfüllt (Gruppe bestätigt) | +2 |
| Abgewiesener Gast errät den Auftrag | +1 |
| Live-Wette richtig | +1 pro Tipp |
| Publikumsliebling (alle außer Türsteher stimmen ab, nicht für sich selbst) | +1 |
| Türsteher hält den Auftrag ein und keiner errät ihn | +2 |
| Türsteher gefeuert | 0 für den Türsteher |
| Club-Regel gebrochen und gemeldet | −1 |
| Joker „Goldene VIP-Karte“ und der Gast kommt rein | +1 für den Türsteher |
| Peak-Time (E-03, Testregel) | alle Punkte der Runde doppelt, auch die des Türstehers |

Punkteliste zum Abschreiben:

| Runde | Akt | Spieler 1 | Spieler 2 | Spieler 3 | Spieler 4 | Spieler 5 |
| :--- | :--- | ---: | ---: | ---: | ---: | ---: |
| 1 | | | | | | |
| 2 | | | | | | |
| 3 | | | | | | |
| 4 | | | | | | |
| 5 | | | | | | |
| **Summe** | | | | | | |

## Darauf achten (für 0P.5)

- **Bann + Pflicht:** Lässt der Türsteher trotzdem nur Freunde rein? Sind die Aufträge zu leicht oder zu schwer zu erraten?
- **Live-Wetten:** Sind die Wartenden beschäftigt, oder schauen sie aufs Handy?
- **Peak-Punkte (E-03):** Hat der Türsteher der Peak-Time einen Vor- oder Nachteil? Kippt die Verdopplung die Partie?
- **Beschwerde (E-04):** Wird sie genutzt? Fühlt sich „Gefeuert!“ als einzige Strafe fair an?
- **Karten:** Welche Rollen, Ausreden und Stichworte haben Lacher gebracht, welche hat keiner verstanden? IDs notieren (stehen klein unten auf jeder Karte).
- **Abnahme MP:** Will die Gruppe von sich aus eine zweite Partie? Reden auch die Stillen?
