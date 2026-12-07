# Kartenideen aus der Testgruppe

**Grundlage:** E-15 (entschieden 07.12.2026): Sebastian schreibt alle finalen Kartentexte allein. Die Papier-Test-Gruppe darf Ideen einreichen. Eine Idee ist ein Anstoß, kein fertiger Text: Sebastian formuliert jede Karte selbst neu, deshalb braucht es weder Co-Autoren-Vertrag noch Rechteabtretung. Wer eine Idee eingereicht hat, die ins Spiel kommt, steht auf Wunsch im Abspann unter „Ideen aus der Testgruppe“.

## So reicht man eine Idee ein

Eine Zeile pro Idee, per Nachricht an Sebastian oder direkt nach dem Papier-Test auf dem Beobachtungsbogen:

| Art | Idee in Stichworten | Wofür gut? | Name für den Abspann (freiwillig) |
| :--- | :--- | :--- | :--- |
| Rolle | Kellner, der selbst Durst hat | Schnell zu spielen, Stimme ist sofort klar | |
| Ausrede | Ich bin der Fahrer vom Brautpaar | Passt zur Hochzeit | |
| Geheimziel | Den Türsteher dreimal loben, ohne zu lügen | | |
| Auftrag | Wer einen Witz erzählt, bleibt draußen | | |

**Art** ist eine von: Rolle, Ausrede, Geheimziel, Auftrag, Joker, Club.

## Was nicht geht

- Echte Personen, Marken, Figuren aus Filmen, Serien oder Spielen (Liste in `tools/karten_sperrliste.txt`).
- Witze auf Kosten von Herkunft, Religion, Behinderung, Aussehen oder sexueller Orientierung.
- Ganze ausformulierte Kartentexte zum Übernehmen. Eine Idee in Stichworten reicht und ist genau, was gebraucht wird.

## Was Sebastian damit macht

1. Ideen sammeln, Dubletten zu bestehenden Karten streichen (`python3 tools/karten_tabelle.py --lang de` zeigt alle Karten).
2. Selbst formulieren, nach [SCHREIBEN.md](SCHREIBEN.md), mit DE und EN.
3. In die JSON-Datei eintragen, `python3 tools/karten_linter.py` und `python3 tools/karten_sprache.py` laufen lassen.
4. Name für den Abspann notieren (Liste folgt mit dem Abspann).
