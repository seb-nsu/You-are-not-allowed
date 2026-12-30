# Kommst hier nicht rein – Konsolidiertes Gameplay- & Technik-Konzept

**Stand:** 10. Dezember 2026 · **Version:** 1.1 (zusammengeführt; Entscheidungen vom 07. und 10.12.2026 eingetragen)

Dieses Dokument ist der gemeinsame Arbeitsstand für das Spiel. Es ersetzt zwei ältere Quellen:

- **Konzept-PDF** „Konzept: Kommst hier nicht rein“ (29.11.2026): Pitch, Markt, Grundregeln, Geschäftsmodell, Produktionsplan.
- **Spec** „Ausgearbeitetes Gameplay- & Technik-Konzept (Handoff für Claude)“: verfeinerte Mechaniken, Audio- und Netzwerk-Architektur, Solo-Pipeline, 3-Wochen-Prototyp.

Wo sich beide widersprochen haben, ist hier eine Variante festgelegt. Solche Stellen sind so markiert:

- **[Festgelegt]** Die plausibelste Variante wurde gewählt; Begründung steht im [Änderungsprotokoll](#16-änderungsprotokoll-widersprüche-und-ihre-auflösung).
- **[Offen E-xx]** Eine Entscheidung, die Sebastian treffen muss. Bis dahin gilt die genannte Empfehlung als Arbeitsannahme. Alle offenen Punkte stehen gesammelt in [Abschnitt 17](#17-offene-entscheidungen).

---

## Inhalt

1. [Pitch](#1-pitch)
2. [Markt und Konkurrenz](#2-markt-und-konkurrenz)
3. [Partie und Rundenablauf](#3-partie-und-rundenablauf)
4. [Karten](#4-karten)
5. [Punkte](#5-punkte)
6. [Mechaniken gegen Wartezeit und Freundes-Bias](#6-mechaniken-gegen-wartezeit-und-freundes-bias)
7. [Clubs](#7-clubs)
8. [Spielmodi](#8-spielmodi)
9. [Schutz in öffentlichen Lobbys](#9-schutz-in-öffentlichen-lobbys)
10. [Progression](#10-progression)
11. [Look, Sound und Clips](#11-look-sound-und-clips)
12. [Preis und Geschäftsmodell](#12-preis-und-geschäftsmodell)
13. [Technisches Konzept](#13-technisches-konzept)
14. [Produktions-Pipeline und KI-Einsatz](#14-produktions-pipeline-und-ki-einsatz)
15. [Produktionsplan und Go/No-Go](#15-produktionsplan-und-gono-go)
16. [Änderungsprotokoll: Widersprüche und ihre Auflösung](#16-änderungsprotokoll-widersprüche-und-ihre-auflösung)
17. [Offene Entscheidungen](#17-offene-entscheidungen)
18. [Risiken](#18-risiken)
19. [Quellen](#19-quellen)

---

## 1. Pitch

*Kommst hier nicht rein* ist ein Online-Partyspiel für **3 bis 8 Spieler** mit Sprachchat (plus ein Duell-Modus für 2, siehe [8](#8-spielmodi)). Ein Spieler ist der Türsteher, alle anderen müssen ihn in einem kurzen Plädoyer überreden, sie in den Club zu lassen.

| Eckdaten | |
| :--- | :--- |
| Plattform | PC / Steam, Steam Deck |
| Preis | 4,99 $ Einmalkauf |
| Spieldauer | 15–25 Minuten; ab 6 Spielern standardmäßig „Kurze Nacht“ **[Entschieden E-01, 10.12.2026]** |
| Laufende Kosten | keine: keine eigenen Server, keine KI im Spiel |

**Hook in einem Satz:** Du bist ein Pinguin im Smoking, deine Ausrede ist „Ich bin der DJ“, und der Türsteher ist dein bester Freund, der dich niemals reinlassen wird.

**Kernversprechen**

- **Jeder ist sofort lustig.** Rollen- und Ausredekarten liefern das Material, Notfall-Stichworte fangen Sprechblockaden ab. Niemand muss spontan witzig sein.
- **Kurze, harte Entscheidungen.** Der Türsteher lässt nur zwei rein (bei 3–4 Spielern einen). Wer draußen bleibt, will Rache in der nächsten Runde.
- **Gemacht für Clips.** Plädoyers und das Urteil an der Tür sind fertige Kurzvideos.

**Alleinstellungsmerkmale**

1. **Kartenbasierte Improvisation:** Jeder Gast hat Rolle, Ausrede und Geheimziel. Das senkt die Hürde gegenüber reinen Improvisationsspielen.
2. **Der Türsteher spielt mit, statt nur zu richten:** Er hat einen geheimen Auftrag aus Bann- und Pflicht-Regel, den die Gäste erraten müssen.
3. **Club-Wechsel mit eigenen Regeln**, vom Techno-Bunker bis zum Seniorentanztee, teils mit Live-Stimmfiltern.
4. **Kein Sprachmodell, keine Server:** gebaut auf Steam-Peer-to-Peer und Steam-Voice.

---

## 2. Markt und Konkurrenz

Sprachbasierte Partyspiele sind eine solide Nische mit treuen Fans, aber selten ein Millionenhit. Der engste Vergleich, *Guilty as Sock!*, zeigt das realistische Ziel: rund 5.600 Reviews bei 90 % positiv für etwa 5 $.

**Zielgruppe**

- Freundesgruppen mit Discord, die abends etwas Kurzes und Lustiges spielen wollen.
- Streamer mit Community, die Zuschauer mitspielen lassen.
- Fans von Jackbox, Among Us und Improvisationsspielen.

| Spiel | Was es ist | Kennzahlen | Unterschied |
| :--- | :--- | :--- | :--- |
| Guilty as Sock! | Gerichtssaal mit Socken: Anwälte, Ankläger, Richter, Beweiskarten | ca. 5.600 Reviews, 90 % positiv, Spitze 4.167 Spieler, ca. 5,50 $, Ø 2,9 h Spielzeit | Am nächsten dran. Spieler bemängeln, dass alles von Improvisation abhängt, und Verbindungsabbrüche |
| Jackbox Party Pack 12 | Partyspiele mit Handy als Controller | 29,99 $; über 826 Mio. gespielte Partien seit Dez. 2022 | Text statt Sprache, eher für den Raum vor Ort |
| Party Bunch | kostenlose Sammlung, u. a. Gerichtsspiel für 4–8 | Reviews „Gemischt“ | breit gestreut, kein klarer Hook |
| Bargue | Bar mit 12 Spielern, Mafia-Rollen, Überreden per Sprache | Early Access | Werwolf-Prinzip, lange Runden |
| That Game? | Partyspiel für 7–10 Spieler mit sozialer Täuschung | noch nicht erschienen | braucht viele Spieler |

**Folgerungen**

- Der Markt belohnt einen klaren Hook und einen niedrigen Preis.
- Die häufigste Schwäche ist der Improvisationsdruck. Genau den nehmen Rollen-, Ausredekarten und Notfall-Stichworte weg.
- Stabile Verbindungen sind Pflicht, weil Abbrüche in Partyspielen direkt die Reviews treffen.
- Realistisches Ziel ist ein solider Nischenerfolg mit sehr kleinem Budget. Ein Megahit ist möglich, aber nicht der Plan.

---

## 3. Partie und Rundenablauf

### 3.1 Partie

- Eine Partie läuft, bis **jeder Spieler einmal Türsteher** war. Rundenzahl = Spielerzahl. In allen anderen Runden ist man Gast.
- Die Türsteher-Reihenfolge wird zu Beginn zufällig festgelegt.
- **Runde 1 ohne Hausregel** **[Festgelegt 11.12.2026, nach der externen Prüfung]:** In der ersten Runde gilt die Sonderregel des Clubs noch nicht (kein Codewort, kein Tier-Deck, kein Petzen, alle Aufträge erlaubt). So lernen Neue zuerst die Grundregeln. In der Lobby abschaltbar.
- **Ende der Partie:** Wer die meisten Punkte hat, bekommt den **VIP-Titel** und wählt den Startclub der nächsten Partie.
- **[Entschieden E-01, 10.12.2026]** Bei 6–8 Spielern sprengt „jeder einmal Türsteher“ die 25 Minuten (siehe 3.4). Deshalb gilt ab 6 Spielern standardmäßig **„Kurze Nacht“** (höchstens 5 Runden). In der Lobby lässt sich **„Volle Nacht“** (jeder einmal Türsteher) wählen. Die Steam-Seite nennt 15–25 Minuten.

### 3.2 Nachtverlauf in drei Akten

Eine Partie bildet eine eskalierende Partynacht ab. **[Festgelegt]** Weil die Rundenzahl von der Spielerzahl abhängt, werden die Akte so verteilt:

| Akt | Uhrzeit im Spiel | Runden | Besonderheit |
| :--- | :--- | :--- | :--- |
| 1 · Warm-up | 22:00 Uhr | alle Runden vor der Peak-Time | normale Regeln |
| 2 · Peak-Time | 01:00 Uhr | die ⌊(N−1)/2⌋ Runden vor der letzten | Türsteher erhält das **Megafon**, doppelte Punkte **[Entschieden E-03, 10.12.2026]** |
| 3 · Afterhour | 04:00 Uhr | letzte Runde | alle Gäste ziehen zusätzlich eine **Chaos-Karte** |

Beispiele: 3 Spieler = W·P·A; 5 Spieler = W W P P A (entspricht der Spec); 8 Spieler = W W W W P P P A.

### 3.3 Ablauf einer Runde (5 Phasen)

1. **Karten-Draft (20 s)** **[Festgelegt]:** Glücksrad-Animation. Jeder Gast erhält eine offene **Rollenkarte** (das Kostüm am 3D-Avatar wechselt sofort), wählt **1 aus 2 Ausredekarten** und bekommt ein verdecktes **Geheimziel**. Der Türsteher zieht seinen verdeckten **Auftrag**. Gilt die Afterhour, zieht jeder Gast zusätzlich eine Chaos-Karte.
2. **Aufstellung & Club-Check (10 s):** Alle Gäste stehen in der Schlange; die Sonderregel des aktuellen Clubs leuchtet als Neonschild über dem Eingang.
3. **Plädoyer & Kreuzverhör (pro Gast, siehe Tabelle):** Der vorderste Gast tritt ins Tür-Spotlight. Der Türsteher darf unterbrechen und Fragen stellen (in der Peak-Time mit Megafon). Die wartenden Gäste platzieren ihre **Live-Wette** (*Kommt rein*, siehe [6.1](#61-aktive-warteschlange)), können eine **Schlangen-Sabotage** zünden und mit der Tür interagieren (siehe [6](#6-mechaniken-gegen-wartezeit-und-freundes-bias)).
4. **Das Urteil (ca. 5 s Zeitlupe):** Der Türsteher lässt **2 Gäste** rein (bei 3–4 Spielern **1 Gast**). Der Bann geht vor: Passt er auf so viele Gäste, dass die Plätze nicht voll werden, bleiben Plätze leer (siehe [6.2](#62-doppelter-auftrag-und-kontrolle-des-türstehers)). Ein Stempel knallt auf den Screen (`DU KOMMST REIN` / `KOMMST HIER NICHT REIN`), die Stahltür schwingt auf, der gedämpfte Club-Bass dreht kurz voll auf.
5. **Enthüllung & Abrechnung (15 s):** Die abgewiesenen Gäste wählen aus 3 Vorschlägen den vermuteten Auftrag. Danach wird der Auftrag aufgedeckt, die Gruppe bestätigt Geheimziele und kann eine **Gästelisten-Beschwerde** einlegen, dann werden Punkte verteilt. Der nächste Spieler übernimmt die Tür.

**Plädoyerzeit pro Gast** **[Festgelegt]** (dynamisch aus der Spec statt fix 60 s):

| Spieler | Gäste pro Runde | Plädoyer pro Gast | Reinlassen |
| :--- | :--- | :--- | :--- |
| 3–4 | 2–3 | 60 s | 1 |
| 5–6 | 4–5 | 45 s | 2 |
| 7–8 | 6–7 | 35 s | 2 |

### 3.4 Zeitbudget (nachgerechnet)

Fixzeit pro Runde ≈ 50 s (Draft 20 + Aufstellung 10 + Urteil 5 + Abrechnung 15), ohne Übergänge.

| Spieler | Runde | Partie (jeder einmal Türsteher) | Partie „Kurze Nacht“ (max. 5 Runden) |
| :--- | :--- | :--- | :--- |
| 3 | ≈ 2:50 min | ≈ 9 min | – |
| 4 | ≈ 3:50 min | ≈ 15 min | – |
| 5 | ≈ 3:50 min | ≈ 19 min | – |
| 6 | ≈ 4:35 min | ≈ 28 min | ≈ 23 min |
| 7 | ≈ 4:20 min | ≈ 30 min | ≈ 22 min |
| 8 | ≈ 4:55 min | ≈ 39 min | ≈ 25 min |

Die Angaben „ca. 3 Minuten pro Runde“ und „15–25 Minuten“ aus beiden Quellen stimmen damit nur für 4–5 Spieler. Mit „Kurze Nacht“ ab 6 Spielern (E-01, entschieden 10.12.2026) bleiben alle Partien bis 8 Spieler bei höchstens etwa 25 Minuten.

---

## 4. Karten

Alle Karten sind Daten (JSON, siehe [13.4](#134-datengetriebenes-kartensystem-und-steam-workshop)). Keine echten Personen, Marken oder fremden Figuren.

| Kartentyp | Startumfang | Sichtbarkeit | Wirkung | Beispiele |
| :--- | :--- | :--- | :--- | :--- |
| **1. Rollenkarte** | ca. 300 | offen | Identität; tauscht sofort Kostüm-Props (Hut, Brille, Accessoire) am Avatar | „Pinguin im Smoking“, „Übermüdeter Vampir“, „Deine eigene Oma, frisch vom Tanzkurs“ |
| **2. Ausredekarte** | ca. 200 | offen | Grund für den Clubbesuch + **3 Notfall-Stichworte** | „Ich bin der Haupt-DJ“, „Meine Jacke hängt noch drin“, „Hygiene-Kontrolle vom Ordnungsamt“ |
| **3. Geheimziel** | ca. 80 | nur Gast | **+2** bei Erfüllung; die Gruppe bestätigt oder ficht per Klick an | „Baue 3× das Wort ‚Karotte‘ ein“, „Bring den Türsteher hörbar zum Lachen“, „Sorge dafür, dass dein Hintermann abgewiesen wird“ |
| **4. Türsteher-Auftrag** | ca. 60 | nur Türsteher | **1 Bann-Regel + 1 Pflicht-Regel**; **+2**, wenn eingehalten, **+1** dazu, wenn höchstens die Hälfte der Abgewiesenen ihn errät | Bann: „Keine Tiere reinlassen“ · Pflicht: „Lass jemanden rein, der dich siezt“ · „Lass niemanden rein, der lügt, obwohl alle lügen“ |
| **5. Joker & Chaos** | ca. 20 | verdeckt bis zur Zündung | Trumpfkarte, die ein laufendes Plädoyer umwirft | siehe unten |

**Notfall-Stichworte (3-Stufen-Fächer):** Jede Ausredekarte hat unten drei optionale Argumente, z. B. bei „Ich bin der DJ“: `1. USB-Stick im Kühlschrank vergessen` · `2. Spiele heute nur Tiefkühl-Techno` · `3. Der Chef kennt mich als DJ Pingu`. Wer frei improvisieren will, ignoriert sie; wer hängt, liest sie ab.

**Joker & Chaos-Karten** **[Festgelegt]** (PDF-Joker und Spec-Chaos-Karten sind ein Deck):

- Jeder Gast erhält zu Beginn der Partie **einen Joker**, den er **einmal pro Partie** zündet.
- In der **Afterhour** zieht jeder Gast **zusätzlich eine Chaos-Karte** für diese Runde.
- Karten im Startdeck:
  - **Goldene VIP-Kreditkarte / Bestechung:** +1 Sofortpunkt für den Türsteher, wenn er dich reinlässt.
  - **Ich kenne den Chef:** Der Türsteher muss dir eine Frage stellen.
  - **Vordrängeln:** Du tauschst deinen Platz in der Schlange.
  - **Identitätsdiebstahl:** Du klaust deinem Vordermann mitten im Satz Rollen- und Ausredekarte. Zündbar nur, solange er spricht; das Urteil gilt für die neue Rolle.
  - **Ordnungsamt-Razzia:** Blaulicht; der Türsteher muss eine seiner beiden geheimen Regeln laut vorlesen.
  - **Stummfilm-Fluch:** Der Türsteher darf bei dir nur „Mhm“ oder „Mh-mh“ sagen (im Sprachchat hörbar, ein Nicken sähe niemand).
  - **Zeitlupe** (11.12.2026): 15 Sekunden mehr für dein Plädoyer; der Türsteher stellt seine Fragen in Zeitlupe.
  - **Zweite Chance** (11.12.2026): Nach einem „Raus“ legst du einen Satz nach, dann urteilt der Türsteher neu, und dieses Urteil gilt. Ohne neues Urteil bleibt es beim alten.

**Kostüm-Props** **[Festgelegt]:** 300 Rollen bekommen nicht 300 eigene Modelle. Rollen referenzieren Props aus einer Bibliothek (z. B. ~10 Grundkörper, ~40 Hüte, ~20 Brillen, ~30 Accessoires) über die Avatar-Sockets. Die Rollenkarte trägt außerdem **Tags** (z. B. `tier`, `brille`, `hut`), damit Bann-Regeln maschinell geprüft werden können.

**Regel-Kompatibilität:** Aufträge und Clubs tragen Ausschluss-Tags, damit sich nichts widerspricht (z. B. kein Auftrag „Nur wer dich duzt“ im Seniorentanztee).

---

## 5. Punkte

| Ereignis | Punkte |
| :--- | :--- |
| Gast kommt rein | **+3** |
| Gast erfüllt sein Geheimziel (Gruppe bestätigt) | **+2** |
| Abgewiesener Gast errät den Türsteher-Auftrag | **+1** |
| Wartender Gast tippt bei der Live-Wette richtig (nur *Kommt rein*, so viele Tipps wie Plätze) | **+1** pro richtigem Tipp |
| Publikumsliebling der Runde | **+1** |
| Türsteher hält seinen Auftrag ein | **+2** |
| … und höchstens die Hälfte der Abgewiesenen errät ihn | **+1** zusätzlich |
| Türsteher verstößt gegen seinen Auftrag („Gefeuert!“) | **0** Türsteher-Punkte + Praktikanten-Weste in der nächsten Runde |
| Erfolgreiche Gästelisten-Beschwerde | löst „Gefeuert!“ aus, keine zusätzliche −1 **[Entschieden E-04, 10.12.2026]** |
| Gemeldeter Club-Regelverstoß (Petz-Button), wenn die Mehrheit der übrigen Spieler mitpetzt | **−1** |
| Peak-Time | alle Punkte doppelt, auch die des Türstehers **[Entschieden E-03, 10.12.2026]**; Fairness wird im Papier-Test beobachtet |

**Änderung nach der externen Prüfung (11.12.2026)** **[Festgelegt, im Playtest nachjustieren]:** Bisher gab es für jede richtige Wette einen Punkt, auch für *Fliegt raus*. Wer bei 7–8 Spielern immer *Fliegt raus* tippte, holte sicher 4–5 Punkte pro Runde, mehr als ein Einlass. Und der Türsteher bekam seine +2 nur, wenn kein Abgewiesener den Auftrag erriet; bei fünf Abgewiesenen lag die Chance bei rund 13 %. Jetzt zählen nur *Kommt rein*-Tipps (höchstens so viele wie Plätze), der Türsteher bekommt +2 fürs Einhalten und +1, wenn höchstens die Hälfte richtig rät, und ein Petz-Abzug braucht die Mehrheit.

**Publikumsliebling** **[Festgelegt]:** Im Streamer-Modus stimmt der Twitch-Chat ab (`!1`, `!2`, `!3`). Ohne Stream stimmen alle Spieler außer dem Türsteher ab, eigene Stimme ausgeschlossen. Grund: Es gibt während einer Runde keine „bereits eingelassenen“ Gäste, weil das Urteil erst am Rundenende fällt und alle in der nächsten Runde wieder in der Schlange stehen.

---

## 6. Mechaniken gegen Wartezeit und Freundes-Bias

### 6.1 Aktive Warteschlange

- **Live-Wetten:** Jeder wartende Gast hat pro Runde so viele *Kommt rein*-Tipps, wie es Plätze gibt (1 oder 2). Er setzt sie während der Plädoyers, jeweils bis das Plädoyer des Gastes endet, auf den er tippt. Jeder Treffer bringt +1, aufgelöst beim Urteil. *Fliegt raus*-Tipps gibt es nicht mehr (externe Prüfung 11.12.2026).
- **Schlangen-Sabotage (1× pro Runde und Gast):** z. B. *„Laut hüsteln“*, *„VIP-Kordel aushaken“*, *„Falsches Alibi rufen: ‚Stimmt gar nicht, der wohnt neben mir!‘“*.
- **Freie Tür-Interaktionen (mit Cooldown, ohne Spielwirkung):** Avatar leicht bewegen, gegen die Stahltür klopfen (dumpfer Hall), Konfetti werfen.

### 6.2 Doppelter Auftrag und Kontrolle des Türstehers

- Der Auftrag besteht immer aus **Bann-Regel** und **Pflicht-Regel**. Das zwingt den Türsteher, nicht einfach nur Freunde reinzulassen.
- **Prüfung** **[Festgelegt]:** Regeln, die sich auf Kartenmerkmale beziehen (Tier, Brille, Hut), prüft das Spiel über die Tags. Regeln über Gesagtes („erwähnt ein Tier“, „siezt dich“) prüft die Gruppe nach der Enthüllung.
- **Pflicht-Regel unerfüllbar:** Gab es keinen passenden Gast, gilt die Pflicht-Regel als erfüllt.
- **Der Bann geht vor** **[Festgelegt 11.12.2026]:** Kann der Türsteher die Plätze nicht füllen, ohne den Bann zu brechen, bleiben Plätze leer. Die Pflicht zählt nur für Gäste, die nicht unter den Bann fallen. Ein Gast, der beides erfüllt, hilft also nicht bei der Pflicht. Das Spiel lässt leere Plätze nur zu, wenn alle übrigen Gäste unter einen Tag-Bann fallen; bei Gruppen-Banns entscheidet die Runde.
- **Pflichten für den Türsteher selbst** **[Festgelegt 11.12.2026]:** Verlangt die Pflicht etwas vom Türsteher („Stell einem Gast eine Frage“, „Erzähl einen Witz“), muss er es tun. Tut er es nicht, hat er sie gebrochen. Nur wenn der Bann jeden Gast trifft und er deshalb niemanden reinlassen darf, gilt sie als erfüllt (Nachtrag 18.12.2026, `docs/PROTOTYP.md` Annahme 13).
- **Der Auftrag muss greifen** **[Entschieden E-20, 30.12.2026]:** Das Spiel wählt den Auftrag erst, wenn die Rollen feststehen. Nennt ein Auftrag Merkmale, muss mindestens eines davon auf einer Rolle in der Schlange liegen; Aufträge nur über Gesagtes greifen immer. Die beiden Aufträge zum Raten kommen aus demselben Vorrat. Grund: Zu dritt traf vorher jeder zweite Auftrag mit zwei Merkmal-Regeln niemanden, zu acht noch jeder achte (`docs/review/PAPIERSPIEL-2026-12-30.md`). Gibt es weniger als drei greifende Aufträge, gilt die alte Auswahl (`OrderCheck.Applies`).
- **Gästelisten-Beschwerde** **[Entschieden E-04, 10.12.2026]:** Nach der Enthüllung können die abgewiesenen Gäste per Mehrheitsentscheid Beschwerde einlegen, wenn der Türsteher gegen eine nicht automatisch prüfbare Regel verstoßen hat. Eine erfolgreiche Beschwerde löst „Gefeuert!“ aus (statt separat −1). So gibt es eine Strafe, die jeder versteht. **Bremse gegen Rache-Beschwerden:** Jeder Spieler kann pro Partie nur **eine** Beschwerde einlegen. Eine Ja-Stimme verbraucht sie, auch wenn die Beschwerde scheitert. Wer sie verbraucht hat, kann bei späteren Beschwerden nur noch enthalten; die Mehrheit zählt unter den Abgewiesenen, die noch eine haben (Arbeitsannahme für den Papier-Test).

---

## 7. Clubs

Jeder Club ändert **genau eine Regel**; einige greifen zusätzlich in die Audio-Pipeline ein. Regelbrüche werden **von Spielern gemeldet** (Petz-Button), es gibt **keine Spracherkennung**. Ein Abzug zählt erst, wenn mehr als die Hälfte der übrigen Spieler denselben Spieler meldet; jede Meldung ist zugleich eine Bestätigung (gegen Rache-Petzen, externe Prüfung 11.12.2026). In Runde 1 gilt keine Hausregel (siehe 3.1).

| Club | Sonderregel | Technik / Effekt |
| :--- | :--- | :--- |
| **Techno-Bunker** (Start) | Türsteher sagt pro Gast höchstens 3 Wörter | Wortzähler über dem Kopf; Türsteher klickt selbst oder Gäste melden |
| **Seniorentanztee** | Siezen-Pflicht; wer duzt, wird gemeldet | Petz-Button: Tröte + −1 |
| **Raumstation-Lounge** | Jeder Redebeitrag endet mit „Over“ (nicht jeder Satz); Aufträge mit Englisch-Bann kommen hier nicht vor | Funkfilter auf allen Mikros; Rauschen-Squelch am Ende jeder Sprechphase (lautstärkebasiert); fehlendes „Over“ wird gemeldet **[Festgelegt]** |
| **Zoo nach Feierabend** | Alle Rollen aus dem Tier-Deck, Tiergeräusche erwünscht | leichter Pitch-Shift auf allen Gast-Stimmen |
| **Geheimbund-Keller** | Auf einer zufälligen Rollenkarte steckt ein Hinweis auf das Codewort; wer es ausspricht, darf sofort rein | Türsteher bestätigt **stumm** per Knopf, das Plädoyer läuft weiter, und erst mit dem Urteil sehen alle, wer per Codewort drin ist (sonst kennen alle Gäste dahinter das Wort, Festlegung 11.12.2026); der Einlass kommt zusätzlich zu den 2 Plätzen **[Entschieden E-06, 10.12.2026]**; wer per Codewort reinkommt, bricht keinen Bann des Türstehers (zählt aber für die Pflicht) |
| **Hochzeitsfeier** | Jeder Gast muss behaupten, mit dem Brautpaar verwandt zu sein | – |
| **Kindergeburtstag** | Keine Wörter mit mehr als drei Silben | Anzeige blinkt bei Meldung |
| **Superheldenbar** | Jeder Gast hat eine nutzlose Superkraft und muss sie vorführen | – |

- **Wann wechselt der Club?** **[Entschieden E-05, 10.12.2026]** **Jede Runde** ein anderer freigeschalteter Club (so im Pitch versprochen). Der VIP der letzten Partie wählt den Startclub.
- **Zum Start 5 Clubs** **[Entschieden E-07, 10.12.2026]**: Techno-Bunker, Seniorentanztee, Raumstation-Lounge, Zoo nach Feierabend, Geheimbund-Keller (die drei Prototyp-Clubs plus die zwei mit eigener Technik). Die übrigen kommen mit kostenlosen Updates.
- Clubs werden über das Karrierelevel freigeschaltet (siehe [10](#10-progression)).

---

## 8. Spielmodi

| Modus | Wie | Hinweis |
| :--- | :--- | :--- |
| **Online mit Freunden** (Standard) | Lobby über Steam-Freunde oder Einladungscode, Sprachchat im Spiel | Lobbys standardmäßig nur für Freunde |
| **Öffentliche Lobbys** | Lobby-Browser mit Sprache (`DE` / `EN`) und Altersfreigabe | Schutzfunktionen ab Tag 1 (siehe [9](#9-schutz-in-öffentlichen-lobbys)) |
| **Streamer-Modus** | Twitch-Chat stimmt über den Publikumsliebling ab; Stream-Safe-Deck | läuft im Spiel des Streamers, ohne Server |
| **Vor Ort an einem PC** | ein Bildschirm, mehrere Spieler; jeder hat sein Handy als geheimen zweiten Bildschirm | **Noch nicht gebaut. [Entschieden E-17, 12.12.2026]:** ein gemeinsamer Bildschirm für Straße und Plädoyers, geheime Karten, Aufträge, Wetten und Joker auf dem eigenen Handy im WLAN (QR-Code, kein Server) |
| **Friend Pass** | kostenlose Steam-App, die nur Lobbys beitreten kann (nicht selbst öffnen); Freunde ohne Kopie spielen normal online mit, mit eigenem Bildschirm, geheimen Karten und Steam-Voice | **Noch nicht gebaut. [Entschieden E-18, 12.12.2026]:** ersetzt Remote Play Together, das allen Gästen dasselbe Bild streamt und damit geheime Karten nicht verbergen kann |
| **Stammgast-Prüfung (2 Spieler)** | 1 Türsteher vs. 1 Gast + 3 Bot-Gäste mit vorgefertigten absurden Sprüchen | **[Entschieden E-09, 10.12.2026]**: kommt als Update, Bots mit aufgenommenen Sprüchen; Spezifikation in `docs/duel/SPEZIFIKATION.md` |

Ein echter Vor-Ort-Modus mit Handys als Controller bräuchte einen Server und damit laufende Kosten. **[Entschieden E-12, 10.12.2026]:** Kein Vor-Ort-Modus mit Handys; Steam Remote Play Together reicht vorerst (durch E-18 ersetzt: Friend Pass). Nachtrag 12.12.2026: Mit E-17 d kommen die Handys doch, aber über ein kleines Webangebot des Spiels im eigenen WLAN, also ohne Server und laufende Kosten. E-12 bleibt für die Server-Variante gültig.

---

## 9. Schutz in öffentlichen Lobbys

- **Dezibel-Kompressor & Schreischutz:** Übersteuert ein Mikrofon dauerhaft, wird der Spieler automatisch auf 25 % gedrosselt; sein Avatar bekommt ein „Heiser“-Pflaster auf den Mund.
- Ein-Klick-Stummschalten, Melden, Rauswerfen durch den Host.
- Lobby-Filter nach Sprache (`DE` / `EN`) und Altersfreigabe.
- **Stream-Safe / Familienfreundlich-Deck** umschaltbar (entspricht dem „familienfreundlich“-Kartenpaket aus dem PDF).
- Workshop-Decks mit Meldefunktion.

---

## 10. Progression

- **Nachtleben-Karrierelevel** (Erfahrungspunkte pro Partie) schaltet dauerhaft frei: neue Clubs, Türsteher-Stempel (Laser, Schleim, Flammen), VIP-Kordeln, Hüte, Brillen.
- Rein kosmetisch bzw. inhaltlich, keine spielerischen Vorteile.
- **Ergebniskarte** am Partie-Ende: Spitzname, Rolle und beste Ausrede als teilbares Bild.

---

## 11. Look, Sound und Clips

**Schlüsselbild:** die Clubtür bei Nacht, eine Schlange verkleideter Figuren, ein riesiger Türsteher und Bass, der durch die Tür dröhnt. Dieses Bild muss in jedem Clip und auf der Steam-Seite sofort erkennbar sein.

**Look**

- Low-Poly in Neonlicht, PS1-Anmutung: interne Auflösung `1280 × 720` (optional `960 × 540` Retro-Modus), `Nearest`-Filtering, `64 × 64`-Texturen in fester 32-Farben-Neon-Palette.
- Kostüme passen zur Rollenkarte, dazu freischaltbare Hüte und Brillen. Der Türsteher ist doppelt so groß wie die Gäste.
- **[Entschieden E-10, 07.12.2026]** Formsprache: kantig, aber mit runden Proportionen (Blockbench-Stil bewusst angenommen). Regeln in `docs/ART-BIBLE.md`.

**Sound**

- Bass hinter der Tür, der beim Öffnen voll aufdreht; dumpfer Stempel beim Urteil; Kartenmischer-Geräusch.
- Nur lizenzfreie Musik, damit Streams nicht stummgeschaltet werden.

**Eingebaute Clip-Momente**

- Das Urteil in Zeitlupe: Stempel, Gesichtsausdruck, Tür auf oder zu.
- Die Rollenkarte im Bild: Zuschauer sehen sofort, wer hier „ein sehr müder Vampir mit Ausrede DJ“ ist.
- Auftrag aufgedeckt: „Er hat die ganze Zeit nur Leute ohne Hut reingelassen.“

**Clip-Taste:** speichert die letzten 60 Sekunden als Hochformat-Video (9:16) mit Rollen- und Ausredekarte als Overlay. **Datenschutz** **[Festgelegt]:** Eingemischt werden nur die Stimmen der Spieler, die beim Lobby-Beitritt dem **Voice-Clip-Opt-In** zugestimmt haben (granularer als „alle müssen zustimmen“). Technische Umsetzung siehe [13.5](#135-clip-export).

---

## 12. Preis und Geschäftsmodell

Einmalkauf **4,99 $**, kein Abo, keine Mikrotransaktionen. Partyspiele leben davon, dass die ganze Gruppe ohne Zögern mitmachen kann.

- **Preis:** 4,99 $ mit Startrabatt, auf dem Niveau von *Guilty as Sock!* (ca. 5,50 $) und *Meccha Chameleon*.
- **Gästelisten-Pass (Friend's Pass)** **[Entschieden E-02, 10.12.2026]:** Kostenlose Steam-Demo; sobald ein Spieler in der Lobby die Vollversion besitzt, können bis zu 7 Freunde über die Demo mitspielen.
- **Kein Vierer-Paket** **[Entschieden E-02, 10.12.2026]:** Es würde mit dem Gästelisten-Pass konkurrieren. Der Pass senkt die Hürde, dass die ganze Gruppe kaufen muss.
- **Kostenlose Updates:** neue Clubs und Kartenpakete alle 4–6 Wochen (Konkurrent: Ø 2,9 h Spielzeit).
- **Bezahlte Themenpakete** (je 1,99 $, z. B. „Mittelalter“, „Büro-Weihnachtsfeier“, „Gruselnacht“), erst wenn das Grundspiel läuft. Empfehlung: Der Host teilt seine Pakete mit der Lobby, wie bei Workshop-Decks.
- **Workshop:** Community-Kartenpakete kostenlos und unbegrenzt.
- **Sprachen:** Englisch und Deutsch zum Start, danach Spanisch, Portugiesisch (Brasilien), Französisch. Humor wird angepasst, nicht nur übersetzt. Hauptsprache für Clips und Steam-Seite ist **Englisch** (Reichweite), Deutsch ist zweite Sprache **[Entschieden E-11, 10.12.2026]**.

---

## 13. Technisches Konzept

Ziel: **null laufende Serverkosten, stabile Verbindungen, vollständig modbar.**

### 13.1 Engine, Szene, Performance

| Parameter | Festlegung |
| :--- | :--- |
| Engine & Sprache | **Godot 4 (aktuelle Stable, mind. 4.3) mit C# / .NET 8** **[Festgelegt]**; keine Lizenzgebühren, direkter Zugriff auf Steamworks-Wrapper und Audio-Buffer. Unity entfällt. |
| Steamworks-Anbindung | Steamworks.NET.AnyCPU (SDK 1.65) **[Entschieden E-13, 07.12.2026]** |
| Szene | **eine einzige 3D-Hauptszene** (Clubstraße bei Nacht mit Tür, Schlange, Spotlight, Stempel-Overlay). Clubs tauschen nur Lighting-Preset, Neonschild und Requisiten. |
| Avatare | Low-Poly mit modularen Sockets `head`, `jaw_pivot`, `hat_socket`, `glasses_socket` |
| Zielleistung | 60 FPS auf Büro-Laptops und Steam Deck |

### 13.2 Voice-Chat- und Audio-Pipeline

Voice läuft durch Godots Audio-Engine, damit räumliche Wirkung, Club-Bass und Stimmfilter ohne Server funktionieren.

- **Aufnahme & Kodierung:** Steam-Voice-API (`SteamUser.StartVoiceRecording` / `GetVoice` / `DecompressVoice`).
- **Transport:** die komprimierten Pakete über **Steam Networking Sockets** (Valve-Relay / SDR) an alle Peers.
- **Pro Spieler ein `AudioStreamGenerator` und ein eigener `AudioBus`** (bis zu 8):
  1. **Räumliche Staffelung:** Wartende Gäste klingen räumlich versetzt; im Tür-Spotlight wechselt der Bus auf präsentes Nahfeld-Audio.
  2. **Club-Bass-Okklusion:** Musik hinter der Tür läuft durch einen Low-Pass bei `240 Hz`; geht die Tür auf, öffnet der Filter in `0,2 s` auf `20.000 Hz`.
  3. **Live-Stimmfilter** per `AudioEffect`: Raumstation-Lounge (Bandpass + Rausch-Squelch), Zoo (Pitch-Shift), Türsteher-Megafon (Distortion + Slapback-Echo).
  4. **Lip-Sync ohne KI:** RMS-Lautstärke pro Spieler (ca. alle `16 ms`) steuert den Kieferwinkel (`jaw_pivot`) und ein leichtes Hüpfen. Umsetzungshinweis: RMS direkt aus dem dekodierten PCM-Puffer berechnen ist einfacher als ein `AudioEffectSpectrumAnalyzer` pro Bus.
  5. **Schreischutz:** Kompressor/Limiter pro Bus; dauerhaftes Übersteuern drosselt auf 25 %.
- Hinweis: Steam-Voice hat keine Echo-Unterdrückung. Store-Seite und Spiel empfehlen Headsets; zu prüfen in Woche 1.
- Discord nebenher bleibt möglich (Spiel-Voice abschaltbar).

### 13.3 Netzwerk (host-autoritatives P2P)

- **Lobby:** Steam Matchmaking (Freunde, Einladungscode, Lobby-Browser).
- **Transport:** Steam Networking Sockets über Valves Relay (kein Port-Forwarding, keine IP-Weitergabe).
- **State-Sync:** Der Host ist autoritativ und spiegelt nach jedem Rundenschritt den vollständigen Spielzustand (`CurrentRound`, `ClubID`, `BouncerPeerID`, `QueueOrder`, `DrawnCards`, `Scores`, `Bets`, Nachfolge-Liste) als kompaktes JSON (`< 8 KB`) an alle Clients.
- **Host-Migration** **[Festgelegt]:** Fällt der Host aus, übernimmt der nächste Spieler aus einer **im State mitgeführten Nachfolge-Liste** (beim Start nach Ping sortiert). Eine feste Liste verhindert, dass zwei Clients gleichzeitig Host werden; Steam überträgt den Lobby-Besitz passend dazu. Der neue Host lädt den letzten gespiegelten State und setzt fort.
- **Reconnect:** Ein getrennter Gast bleibt als „Auf Toilette“-Pappaufsteller in der Schlange, bis er per Einladung oder Code zurückkommt. Sein Plädoyer wird übersprungen, wenn er an der Reihe ist und fehlt. Fällt der **Türsteher** aus **[Entschieden E-14, 10.12.2026]**, wird die Runde ohne Punkte abgebrochen und am Ende der Nacht nachgeholt.
- **Test-Transport:** Für automatisierte Tests braucht es eine austauschbare Transportschicht (z. B. lokales ENet/UDP), weil mehrere Headless-Instanzen auf einem Rechner nicht gleichzeitig mit Steam laufen können.

### 13.4 Datengetriebenes Kartensystem und Steam Workshop

- Alle Rollen, Ausreden (inkl. Notfall-Stichworte), Geheimziele, Aufträge, Joker/Chaos-Karten und Clubs liegen als JSON in `res://data/decks/`.
- Karten tragen Tags (Props, Kategorien, Ausschlüsse, Stream-Safe-Flag, Sprache).
- **Steam Workshop (`SteamUGC`):** In-Game-Deck-Editor, Upload direkt in den Workshop. Beim Lobby-Start überträgt der Host aktive Workshop-Decks an alle Mitspieler (auch an Demo-Spieler).

### 13.5 Clip-Export

- **Ziel:** Taste drücken, die letzten 60 s als `1080 × 1920`-MP4 (9:16) mit Karten-Overlay und Opt-In-Stimmen speichern, kodiert in einem Hintergrund-Thread.
- **Technisches Risiko** **[Entschieden E-08, 10.12.2026: zum Start Steam-Timeline, eigener Export als Update]:** Godot bringt zur Laufzeit keinen MP4-Encoder mit; nötig wäre z. B. FFmpeg (Lizenz beachten). Ein unkomprimierter 60-s-Videopuffer bräuchte mehrere GB RAM, der Ringpuffer muss also komprimiert oder in niedriger Auflösung/Bildrate arbeiten. Das Hochformat braucht eine eigene Kamera bzw. einen eigenen Render-Ausschnitt.
- **Empfehlung:** Für Prototyp und Start zuerst die **Steam-Timeline-API** nutzen (Markierungen bei Urteil und Enthüllung im Steam-Spielaufnahme-Feature, kein eigener Encoder). Eigener Vertical-Exporter danach.

### 13.6 Twitch-Anbindung

- Der Host verbindet sich direkt per IRC-Socket (anonym, nur lesend) mit dem Chat des Streamers und wertet `!1`, `!2`, `!3` für den Publikumsliebling aus. Kein Server.

### 13.7 Qualitätssicherung

- **Multiplayer-Chaos-Bot** (`godot --headless`, z. B. `--test-lobby`): startet lokal 6 Headless-Clients über den Test-Transport, simuliert 10 Runden inkl. erzwungenem Host-Abbruch und prüft Punkteabrechnung, Reconnect und Karten-Sync.
- **Karten-Linter** (Python, vor jedem Build): Duplikate, Textlänge passend zur Kartenbox, Warnung bei Marken- oder Promi-Namen, Regel-Kompatibilität (Ausschluss-Tags).

---

## 14. Produktions-Pipeline und KI-Einsatz

Grundsatz: **KI hilft beim Bauen, im Spiel läuft sie nicht.**

| Bereich | Werkzeug / KI-Einsatz | Regel |
| :--- | :--- | :--- |
| Programmierung | Claude Code: Lobby, Netzwerk, Spielablauf, Steam-Anbindung, Kartensystem, Tests | Spielgefühl und Review durch Menschen |
| 3D-Modelle | Claude Code steuert **Blockbench über MCP** (z. B. `blockbench-mcp` oder `blockbench-mcp-plugin`): Blockout, Hierarchie mit Sockets, Kontroll-Screenshots, Export als `.glb` nach Godot. Dazu eigene Blockbench-Export-Plugins (JS) und Skripte auf `.bbmodel`-JSON. | siehe Offenlegung unten **[Entschieden E-10, 07.12.2026]** |
| Texturen | Von Hand in **Aseprite**; Build-Skript exportiert per `aseprite -b source.aseprite --sheet export.png --data export.json` | handgemacht |
| Kartentexte | Ideenlisten und Duplikat-Prüfung mit KI | **finale Texte und Notfall-Stichworte selbst schreiben** |
| Tests | automatisierte Lobby-, Reconnect- und Host-Wechsel-Tests | – |
| Übersetzung | KI-Rohentwurf | Humor-Anpassung durch Muttersprachler |

**Steam-KI-Offenlegung** **[Festgelegt, E-10 entschieden 07.12.2026: Offenlegung]:** Das Ziel aus beiden Quellen, ohne KI-Hinweis zu erscheinen, ist nur sauber erreichbar, wenn alles, was im Spiel landet, wirklich von Hand stammt. Für Code gilt das als unproblematisch. Für **von Claude gebaute 3D-Modelle** ist das unklar: Ein bloßes „Nachveredeln der Proportionen“ macht ein KI-erstelltes Modell nicht zu einem handgemachten. Entweder die finalen Modelle werden von Hand gebaut (KI nur für Platzhalter und Blockouts, so wie im PDF), oder der KI-Einsatz wird ehrlich offengelegt. Vor dem Release gegen die dann gültigen Valve-Regeln prüfen.

---

## 15. Produktionsplan und Go/No-Go

Gesamt: rund **vier Monate für ein bis zwei Personen** **[Festgelegt]** (PDF-Plan als Rahmen, Spec-Details eingefügt). Ein schlankerer 2–3-Monats-Umfang wäre möglich, dann ohne Playtest-Phase und Workshop.

| # | Phase | Dauer | Inhalt | Weiter, wenn |
| :--- | :--- | :--- | :--- | :--- |
| 0 | **Papier-/Discord-Test** | 1 Woche Vorbereitung, 1 Abend Test | 0 Code. ~40 Rollen-, Ausrede- und Geheimziel-Karten + Türsteher-Aufträge als Text; 30-minütige Discord-Runde mit 4–5 Freunden. Auch testen: Bann+Pflicht-Auftrag, Live-Wetten, Peak-Punkte. | Die Gruppe will von sich aus eine zweite Partie, und auch Stille kommen ins Reden. |
| 1 | **Digitaler Prototyp** | 3 Wochen | siehe unten | In 5 Testrunden mit fremden Gruppen lacht jeder mindestens einmal laut. |
| 2 | **Clip-Test** | 1 Woche | fünf echte Rundenausschnitte als Kurzvideos auf TikTok, X, YouTube Shorts | Mindestens ein Clip läuft deutlich besser als der Kanal-Durchschnitt. |
| 3 | **Vertical Slice** | 4 Wochen | finaler Look, drei Clubs, 200 Karten, Host-Migration & Reconnect, Steam-Seite online | – |
| 4 | **Steam Playtest** | 3 Wochen | offener Test mit Streamern und Discord-Community, Fokus Verbindungen | < 5 % der Partien brechen wegen Verbindungen ab. |
| 5 | **Start-Inhalt** | 4 Wochen | fünf Clubs, voller Kartenumfang, Workshop-Editor, Streamer-Modus, Clip-Taste | – |
| 6 | **Start** | – | danach wöchentliche Fixes, alle 4–6 Wochen ein Inhalts-Update | > 85 % positive Reviews in den ersten zwei Wochen. |

**Digitaler Prototyp im Detail** **[Festgelegt]** (Spec-Wochenplan, auf den PDF-Umfang zugeschnitten):

| Woche | Fokus | Abnahme |
| :--- | :--- | :--- |
| 1 | Steamworks-Lobby über Valve-Relay, Steam-Voice mit räumlichem Audio, Lautstärke-Lip-Sync, Tür-Low-Pass, erste Blockbench-Blockouts | Stabile Sprache für bis zu 8 Spieler ohne Echo oder merkliche Verzögerung |
| 2 | Runden-State-Machine (5 Phasen), Stempel-Urteil in Zeitlupe, Live-Wetten, 50–80 Karten inkl. Notfall-Stichworte, 4 Joker/Chaos-Karten | Eine komplette 3-Runden-Partie läuft ohne Softlock bis zur VIP-Siegerehrung |
| 3 | Clubs: Techno-Bunker, dazu Seniorentanztee und Raumstation-Lounge (Funkfilter) als Stretch; Steam-Timeline-Markierungen | Go/No-Go des digitalen Prototyps (siehe oben) |

Host-Migration, Reconnect-Tests und der eigene Vertical-Clip-Exporter wandern in den Vertical Slice bzw. Start-Inhalt, damit der Prototyp in drei Wochen realistisch bleibt.

---

## 16. Änderungsprotokoll: Widersprüche und ihre Auflösung

| # | Thema | PDF | Spec | Festgelegt |
| :--- | :--- | :--- | :--- | :--- |
| 1 | Plädoyerzeit | 60 s bzw. 45–60 s | 60/45/35 s nach Lobbygröße | Spec-Staffelung |
| 2 | Draft-Dauer | 20 s | 15 s | 20 s, weil der Gast jetzt 1 aus 2 Ausreden wählt |
| 3 | Rundendauer / Partiedauer | ca. 3 min / 15–25 min | ca. 3 min / 15–25 min | Beides nur bei 4–5 Spielern haltbar → E-01 |
| 4 | Türsteher-Auftrag | eine Regel | Bann- + Pflicht-Regel | Spec |
| 5 | Joker | 15 Joker, 1× pro Partie | 20 Joker & Chaos-Karten, 1× pro Partie + Afterhour-Chaos-Karte | ein gemeinsames Deck (20), 1 Joker pro Gast und Partie, Chaos-Karte zusätzlich in der Afterhour |
| 6 | Megafon | – | in 2.1 immer, in 1. nur Peak-Time | nur Peak-Time |
| 7 | 3-Akte vs. Rundenzahl | jeder einmal Türsteher | Akte für Runde 1–5 | Akte proportional auf N Runden verteilt |
| 8 | Abstimmungen durch „bereits Eingelassene“ | Publikumsliebling | Publikumsliebling + Gästelisten-Beschwerde | Geht nicht, weil das Urteil erst am Rundenende fällt. Publikumsliebling durch alle Nicht-Türsteher, Beschwerde nach der Enthüllung durch Abgewiesene |
| 9 | Geheimziel „linker Nachbar“ | linker Nachbar | Hintermann | Hintermann (online gibt es keinen Sitznachbarn) |
| 10 | Raumstation „sonst rauscht das Mikro“ | automatisch | automatisch | Bräuchte Spracherkennung. Rauschen am Ende jeder Sprechphase, fehlendes „Over“ wird gemeldet |
| 11 | Zoo | Tiergeräusche Pflicht | Pitch-Shift | beides: Tier-Deck + Pitch-Shift, Geräusche erwünscht |
| 12 | Club-Wechsel | „jede Runde“ (USP) und „VIP wählt Club für nächste Partie“ | aktueller Club pro Runde | → E-05 |
| 13 | Engine | Godot 4 oder Unity | Godot 4.3+ C# | Godot C# |
| 14 | Host-Nachfolge | „ein anderer übernimmt“ | niedrigster Ping | feste Nachfolge-Liste im State |
| 15 | Voice-Opt-In für Clips | alle müssen zustimmen | Opt-In pro Spieler | pro Spieler |
| 16 | Spielerzahl | 3–8 | 3–8 + 2-Spieler-Duell | Duell als Modus, Zeitpunkt → E-09 |
| 17 | Kaufmodell | Vierer-Paket | Gästelisten-Pass (Demo) | → E-02 |
| 18 | Grafik und KI | alle Figuren handgemacht, KI nur Platzhalter | Claude baut Modelle per Blockbench, Proportionen von Hand | → E-10 |
| 19 | Figurenstil | weich, rundlich | Blockbench (kantig) | → E-10 |
| 20 | Umfang digitaler Prototyp | 1 Club, 50 Karten | 3 Clubs, 80 Karten, Host-Migration, Clip-Export | 1 Pflicht-Club + 2 Stretch, 50–80 Karten; Migration und Clip-Export später |
| 21 | „< 5 % Abbrüche“ | Steam Playtest | Woche 3 | Steam Playtest (erst dort gibt es genug Partien) |
| 22 | Papier-Test | 1 Woche | 1 Abend | 1 Woche Vorbereitung, 1 Abend Test |
| 23 | Gästelisten-Beschwerde vs. „Gefeuert!“ | – | zwei getrennte Strafen | → E-04 |
| 24 | Punkte und Regeln nach der externen Prüfung (Codex, Gemini, 11.12.2026) | – | – | Live-Wetten nur *Kommt rein*, Türsteher +2/+1, Bann geht vor, Türsteher-Pflichten, stummes Codewort, Petzen mit Mehrheit, Runde 1 ohne Hausregel; Auswertung in `docs/review/PRUEFUNG-2026-12-11.md` |

---

## 17. Offene Entscheidungen

Stand 30.12.2026: Alle Entscheidungen E-01 bis E-22 sind getroffen. Die Tabelle bleibt als Nachweis stehen; neue offene Fragen bekommen die nächste freie Nummer (E-23 …), und bis zur Entscheidung gilt die Empfehlung als Arbeitsannahme.

| ID | Frage | Optionen | Entscheidung |
| :--- | :--- | :--- | :--- |
| **E-01** | Wie lang darf eine Partie bei 6–8 Spielern sein? | a) Jeder einmal Türsteher, bis ~40 min · b) Lobby-Option „Kurze Nacht“ (max. 5 Runden) · c) Plädoyers bei 7–8 auf 25 s kürzen | **Entschieden (10.12.2026):** b), ab 6 Spielern standardmäßig „Kurze Nacht“ (höchstens 5 Runden), „Volle Nacht“ als Lobby-Option; Steam-Seite „15–25 Minuten“ |
| **E-02** | Gästelisten-Pass oder Vierer-Paket? | a) Nur Gästelisten-Pass · b) Nur Vierer-Paket · c) beides | **Entschieden (10.12.2026):** a) nur Gästelisten-Pass, kein Vierer-Paket; Umsatzrisiko im Playtest beobachten |
| **E-03** | Doppelte Punkte in der Peak-Time? | a) alle Punkte doppelt, auch Türsteher · b) nur Gast-Punkte · c) keine Verdopplung, nur Megafon | **Entschieden (10.12.2026):** a) alle Punkte doppelt, auch Türsteher; Fairness im Papier-Test prüfen |
| **E-04** | Wie hängen Gästelisten-Beschwerde und „Gefeuert!“ zusammen? | a) Beschwerde löst „Gefeuert!“ aus · b) zwei getrennte Strafen (−1 und 0 Punkte) | **Entschieden (10.12.2026):** a) Beschwerde löst „Gefeuert!“ aus; jeder Spieler hat nur eine Beschwerde pro Partie (Bremse gegen Rache) |
| **E-05** | Wechselt der Club jede Runde oder jede Partie? | a) jede Runde · b) jede Partie, VIP wählt | **Entschieden (10.12.2026):** a) jede Runde, der VIP wählt den Startclub |
| **E-06** | Zählt der Geheimbund-Sofort-Einlass zu den 2 Plätzen? | a) zusätzlich · b) verbraucht einen Platz | **Entschieden (10.12.2026):** a) zusätzlich |
| **E-07** | Welche 5 Clubs zum Start? | – | **Entschieden (10.12.2026):** Techno-Bunker, Seniorentanztee, Raumstation-Lounge, Zoo, Geheimbund-Keller |
| **E-08** | Clip-Funktion zum Start | a) Steam-Timeline-Markierungen · b) eigener 9:16-Exporter · c) beides | **Entschieden (10.12.2026):** a) zum Start, b) als Update |
| **E-09** | 2-Spieler-Duell „Stammgast-Prüfung“ | a) zum Start · b) als Update · c) streichen; Bots mit aufgenommenen Sprüchen oder System-Sprachausgabe | **Entschieden (10.12.2026):** b) als Update, mit aufgenommenen Sprüchen; Spezifikation, Sprüche und Aufgaben in `docs/duel/` |
| **E-10** | Wer baut die finalen Figuren, und in welchem Stil? | a) von Hand (KI nur Blockout/Platzhalter) · b) Claude via Blockbench + ehrliche KI-Offenlegung | **Entschieden (07.12.2026):** b) Claude baut final in Blockbench, kantig mit runden Proportionen, KI-Einsatz wird offengelegt; siehe `docs/ART-BIBLE.md` |
| **E-11** | Hauptsprache für Clips und Steam-Seite | Englisch / Deutsch | **Entschieden (10.12.2026):** Englisch Hauptsprache, Deutsch zweite Sprache |
| **E-12** | Echter Vor-Ort-Modus mit Handys? | ja (Server, laufende Kosten) / nein | **Entschieden (10.12.2026):** nein, Remote Play Together reicht vorerst |
| **E-13** | Steamworks-Wrapper für C# | Steamworks.NET / Facepunch.Steamworks | **Entschieden (07.12.2026):** Steamworks.NET.AnyCPU, siehe `docs/review/E-13-STEAMWORKS.md` |
| **E-14** | Was passiert, wenn der Türsteher die Verbindung verliert? | a) Runde ohne Punkte abbrechen, später nachholen · b) nächster Spieler übernimmt sofort | **Entschieden (10.12.2026):** a) |
| **E-15** | Wer schreibt die Karten? | allein / mit Co-Autoren | **Entschieden (07.12.2026):** Sebastian schreibt allein, die Testgruppe darf Ideen einreichen (`docs/cards/IDEEN.md`) |
| **E-16** | Altersfreigabe | frech (ab 16) / familienfreundlich mit optionalem „ab 18“-Paket | **Entschieden (07.12.2026):** frech, ab 16; Karten mit `stream_safe: false` filtert der Stream-Safe-Schalter heraus |
| **E-17** | Modus für mehrere Spieler an einem Rechner („Couch-Modus“, Grundlage für Remote Play Together)? | a) nicht bauen, Offline-Spielen übernimmt das Kartenspiel · b) Couch-Modus mit Weiterreichen (ca. 9,5 Tage) · c) wie b) plus Controller je Spieler und Remote-Play-Anbindung (ca. 12 bis 13 Tage) · d) Handys im eigenen WLAN als zweiter Bildschirm (zusätzlich ca. 8 bis 12 Tage) | **Entschieden (12.12.2026):** d) Handys im eigenen WLAN. Braucht die lokalen Sitze aus b), aber keinen Weiterreich-Bildschirm; zusammen ca. 14 bis 18 Tage. Zeitpunkt nach dem Steam-Playtest (Phase 4). Prüfung: `docs/review/AN-EINEM-RECHNER.md` |
| **E-18** | Wie spielen Freunde ohne eigene Kopie mit? | a) Steam Remote Play Together (alle sehen dasselbe Bild) · b) Remote Play Together plus Handy über das Internet (braucht Vermittlungsserver) · c) Friend Pass: kostenlose Steam-App, die nur beitreten kann | **Entschieden (12.12.2026):** c) Friend Pass. Braucht eine zweite App-ID mit Store-Seite, einen Schalter „nur beitreten“ und einen Test, ob Gratis- und Vollversion dieselben Lobbys finden |
| **E-19** | Welche Lizenz bekommt das öffentliche Repo? | a) alle Rechte vorbehalten · b) Code unter MIT, Inhalte vorbehalten · c) PolyForm Noncommercial | **Entschieden (29.12.2026):** a) alle Rechte vorbehalten, Text in `LICENSE`, Gründe in `docs/review/LIZENZ.md` |
| **E-20** | Was tun, wenn der Auftrag an diesem Tisch niemanden trifft? | a) lassen · b) Auftrag nach den Rollen wählen und nur Aufträge nehmen, die greifen | **Entschieden (30.12.2026):** b), im Steam-Spiel und am Tisch (dort zieht der Türsteher bis zu dreimal neu). Siehe 6.2 |
| **E-21** | Papierspiel: „Auftrag prüfen“ und Beschwerde überschneiden sich | a) lassen · b) ein Verfahren: Ein Abgewiesener legt seine Beschwerde-Karte und nennt die Stelle, die anderen Gäste stimmen ab | **Entschieden (30.12.2026):** b), nur am Tisch (`docs/cards/PAPIERSPIEL.md`). Das Steam-Spiel bleibt bei E-04 |
| **E-22** | Papierspiel: Personenzahl und Dauer | a) „3 bis 8, 20 bis 30 Minuten“ · b) „4 bis 8, am besten 5 bis 6“, zu dritt ohne Beschwerde und der Türsteher kürt den Publikumsliebling; Dauer vorläufig „30 bis 60 Minuten“ | **Entschieden (30.12.2026):** b); die Dauer wird beim ersten Tisch-Test gemessen (`docs/cards/TISCHTEST.md`) |

---

## 18. Risiken

| Risiko | Gegenmaßnahme |
| :--- | :--- |
| Funktioniert nur mit der richtigen Gruppe | Karten und Notfall-Stichworte geben Material vor; Freundes-Lobbys als Standard; ehrliche Store-Seite („Am besten mit Freunden und Sprachchat“) |
| Wartezeit in der Schlange | Live-Wetten, Sabotage, Tür-Interaktionen, gestaffelte Plädoyerzeit |
| Freundes-Bias des Türstehers | Bann- + Pflicht-Regel, „Gefeuert!“, Gästelisten-Beschwerde |
| Unangenehmes Verhalten in öffentlichen Lobbys | Schreischutz, Melden, Stummschalten, Rauswerfen, Lobbys nach Sprache und Alter |
| Schnell langweilig (Konkurrent Ø 2,9 h) | 3-Akte-Nacht, Karrierelevel, Clubs und Kartenpakete alle 4–6 Wochen, Workshop |
| Verbindungsabbrüche ruinieren Partien | Valve-Relay, Reconnect, Host-Migration, Chaos-Bot-Tests, Fokus im Playtest |
| Echo ohne Headset (Steam-Voice ohne Echo-Unterdrückung) | Headset-Empfehlung, Test in Woche 1, Discord als Ausweg |
| Clip-Export technisch aufwendig | zuerst Steam-Timeline, eigener Exporter später |
| Humor lässt sich schwer übersetzen | erst Englisch und Deutsch, dann Muttersprachler |
| Steam-KI-Offenlegung schadet dem Erfolg | finale Inhalte von Hand, sonst ehrlich offenlegen; Regeln vor Release prüfen |
| Kopien nach einem Erfolg | schnelle Updates, Community-Karten, eigene Figuren als Wiedererkennung |
| Rechtliche Probleme durch Karteninhalte | keine echten Personen, Marken, fremden Figuren; Linter; Workshop-Meldefunktion |
| Gästelisten-Pass kostet Umsatz | im Playtest und nach Start beobachten, ggf. Spielerzahl für Demo-Gäste begrenzen |

---

## 19. Quellen

- Marktanalyse: Erfolgreiche Indie- und KI-Spiele 2025–2026 (eigener Bericht): <https://claude.ai/artifact/Uw5ipDMQorSKf22oQhjxJk>
- Steam: Guilty as Sock! <https://store.steampowered.com/app/3400930/>
- Raijin: Guilty as Sock! Reviews und Spielerspitze <https://raijin.gg/app/3400930/Guilty_as_Sock>
- Datahumble: Guilty as Sock! Spielzeit und Preis <https://datahumble.com/guilty-as-sock-3400930>
- Steambase: Guilty as Sock! Spielerspitze <https://feature-sb-774-seo-create-cl.web-app-326.pages.dev/games/guilty-as-sock>
- Vaporlens: Zusammenfassung der Reviews zu Guilty as Sock! <https://vaporlens.app/app/3400930/guilty_as_sock/stats>
- Gamespress: Jackbox Party Pack 12, Spielzahlen <https://www.gamespress.com/All-Five-Games-in-The-Jackbox-Party-Pack-12-Announced>
- Steam: Party Bunch <https://store.steampowered.com/app/2093330/Party_Bunch/>
- Steam: Bargue <https://store.steampowered.com/app/2004100>
- Steam: That Game? <https://store.steampowered.com/app/3916460>
- Steam: Leave a Message (Workshop für eigene Kartenpakete) <https://store.steampowered.com/app/4543590>
