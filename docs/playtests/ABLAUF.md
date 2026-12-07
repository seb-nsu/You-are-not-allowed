# Testrunden mit fremden Gruppen (Aufgabe 1.19): Ablauf

Ziel ist das Go/No-Go des Prototyps (Abnahme M1): Lacht in fünf Testrunden mit fremden Gruppen jede Person mindestens einmal laut? Dazu wollen wir wissen, ob die Gruppe von sich aus eine zweite Nacht spielen will.

Angepasst aus den Playtest-Unterlagen von Two behind the wheel. Statt eines Duos auf der Couch sitzen hier 4 bis 6 Personen an eigenen Rechnern und reden über Steam-Voice.

## Vorher (15 Minuten)

- Alle spielen denselben Build (Commit notieren). Wer nicht im selben Raum sitzt, bekommt ihn vorab.
- Jede Person hat **Kopfhörer** auf. Über Lautsprecher koppelt die Stimme zurück ins Mikro (Echo-Test vom 7. Dezember).
- In Steam unter Einstellungen → Sprache das richtige Mikro einstellen. Steam nimmt nicht das Windows-Standardgerät.
- Wer mag, prüft das Mikro kurz mit `--voice-echo-test`.
- Steam-Aufnahme im Hintergrund an. Das Spiel setzt Markierungen bei Urteil, Enthüllung, Petzen und VIP, so findest du die Momente später schnell.
- Sebastian startet mit `--steam-host` und lädt alle über das Overlay ein. Die anderen starten mit `--steam` und nehmen die Einladung an. Bei App 480 muss das Spiel schon laufen, bevor jemand die Einladung annimmt.
- `BEOBACHTUNG.md` ausdrucken oder auf dem Handy offen haben.
- Erklären nur: „Einer ist Türsteher, alle anderen wollen rein. Lest eure Karten, dann wird geredet.“ Mehr nicht.

## Während (ca. 40 Minuten)

1. Eine Nacht ohne Hilfe. Nur eingreifen, wenn die Gruppe länger als 60 Sekunden festhängt, und das notieren.
2. Auf der Strichliste festhalten, **wer** wann laut lacht. Ein Strich pro Person und Lacher reicht.
3. Nach der Siegerehrung fragen: „Noch eine Nacht?“ Die Antworten wörtlich notieren, bevor du sonst etwas sagst.
4. Wenn die Zeit reicht, die zweite Nacht spielen. Darauf achten, ob die Plädoyers frecher werden, sobald alle die Regeln kennen.
5. Auf die Club-Regeln achten. Zählt im Techno-Bunker jemand mit? Wird im Seniorentanztee gesiezt und gepetzt? Sagt auf der Raumstation jemand „Over“?

## Danach (10 Minuten)

- Jede Person füllt `FRAGEBOGEN.md` **allein** aus, ohne die anderen zu hören. Sonst übernimmt einer die Meinung der anderen.
- Screenshot der Siegerehrung machen.
- Steam-Aufnahme: die zwei, drei lustigsten Markierungen als Clip sichern und den Zeitpunkt im Bericht notieren. Vorher alle fragen, ob ihre Stimme im Clip bleiben darf.
- Bericht nach `VORLAGE-BERICHT.md` anlegen: `docs/playtests/2027-01-xx-gruppe-N.md`.

## Auswertung

Claude fasst die fünf Berichte zusammen (Aufgabe 1.21):

- Lach-Quote je Person
- Ja-Quote für „noch eine Nacht“
- welche Karten und Clubs funktioniert haben und welche nicht
- ob der Türsteher genug zu tun hatte
- ob Wetten, Petzen und Joker benutzt wurden

Am Ende steht eine Empfehlung: Go, nachbessern (höchstens zwei Wochen) oder Konzept ändern. Entscheiden tut Sebastian.
