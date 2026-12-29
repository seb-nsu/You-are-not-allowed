# Lizenz für das Repo (Vorschlag)

**Stand:** 29. Dezember 2026 · **Entscheidung:** E-19 in [konzept.md](../konzept.md), Abschnitt 17 · **Status:** offen, die Lizenz wählt Sebastian

Das Repo ist öffentlich und hat keine Lizenzdatei. Rechtlich gilt damit schon „alle Rechte vorbehalten“: Andere dürfen den Code ansehen und auf GitHub forken (GitHub-Nutzungsbedingungen), aber nicht weiterverwenden. Eine Datei macht das für Besucher sichtbar. Das hier ist eine Einschätzung von Claude, keine Rechtsberatung.

## Möglichkeiten

| Variante | Was andere dürfen | Folge für den Verkauf auf Steam |
| :--- | :--- | :--- |
| **a) Alle Rechte vorbehalten** (Empfehlung) | ansehen, sonst nichts | niemand darf Code, Karten oder Grafik legal übernehmen |
| **b) Code unter MIT, Inhalte vorbehalten** | Code frei nutzen, auch verkaufen; Karten, Grafik, Musik und Name nicht | andere dürfen das Spielgerüst mit eigenen Inhalten verkaufen |
| **c) PolyForm Noncommercial 1.0.0** | alles nichtkommerziell nutzen und ändern | kostenlose Abwandlungen sind erlaubt, Verkauf nicht |

Empfohlen ist a): Das Spiel soll verkauft werden, und Kopien stehen in Abschnitt 18 des Konzepts als Risiko. Von a) kann man später jederzeit zu b) oder c) wechseln. Umgekehrt geht das nur für neue Fassungen, einmal vergebene Rechte bleiben bestehen.

## Entwurf der Datei `LICENSE` für a)

`<Name>` ist der Rechteinhaber, wie er öffentlich stehen soll.

```text
Copyright (c) 2026 <Name>. All rights reserved.

This repository is public for viewing only. No permission is granted to use,
copy, modify, distribute or sell the source code, card texts, artwork, music
or any other content, in whole or in part, without prior written permission.
Rights granted by the GitHub Terms of Service (viewing and forking on GitHub)
remain unaffected.

Third-party components keep their own licenses, including:
- game/addons/AsepriteWizard, game/addons/gdUnit4, game/addons/godot_ai
  (see the LICENSE file in each folder)
- game/assets/fonts (SIL Open Font License 1.1, see the *-OFL.txt files)
- other assets and libraries as listed in docs/ASSETS.md
```

## Was unabhängig von der Wahl gilt

- Fremde Teile behalten ihre Lizenz. MIT und OFL verlangen, dass ihre Texte mitgeliefert werden, auch im verkauften Spiel. Ob der Export sie heute enthält, ist hier nicht geprüft.
- Viele Inhalte sind mit KI entstanden ([ASSETS.md](../ASSETS.md), [KI-OFFENLEGUNG.md](../KI-OFFENLEGUNG.md)). Annahme: Rein KI-erzeugte Teile sind womöglich nicht urheberrechtlich geschützt, dann schützt sie auch keine Lizenz. Vor dem Verkauf fachlich klären lassen.
