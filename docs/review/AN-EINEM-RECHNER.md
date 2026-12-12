# Spielen an einem Rechner: Machbarkeit und Aufwand

**Stand:** 10. Dezember 2026, als offene Entscheidung E-17 im Konzept seit 11. Dezember 2026 · Prüfung ohne Code-Änderung · Grundlage: `docs/konzept.md` (Abschnitt 3, 8, 13.3), `docs/PROTOTYP.md`, Code in `core/` und `game/src/` (Stand `main`, c053a02)

**Entscheidung (12.12.2026):** Sebastian hat sich für Lösung D entschieden (Handys im eigenen WLAN), siehe Konzept E-17. Die Empfehlung unten ist damit überholt.

## Kurzfassung

- **Machbar, und billiger als gedacht.** Der Kern kann es fast schon: Jeder Spieler ist eine eigene `ClientSession` mit geschwärzter Sicht, genau so laufen heute die Bots über das Loopback-Netz. Für einen Couch-Modus braucht es mehrere menschliche „Sitze“ auf einem Rechner statt einem, und eine Oberfläche, die geheime Karten nur dem gerade dran Sitzenden zeigt.
- **Aufwand:** rund **9 bis 10 Arbeitstage** für einen spielbaren Couch-Modus mit Weiterreichen, **+2 Tage** für einen Controller je Spieler, **+1 bis 2 Tage**, damit Remote Play Together damit richtig funktioniert. Dazu ein Testabend am Tisch.
- **Das eigentliche Problem ist nicht die Technik, sondern das Tempo.** Weiterreichen kostet pro Runde etwa 1 bis 1,5 Minuten mehr. Eine 5er-Partie wird dadurch rund 6 bis 8 Minuten länger.
- **Wichtiger Fund:** Konzept 8 nennt „Vor Ort an einem PC, mit Remote Play Together“ als Modus. Den gibt es im Spiel noch nicht. Es gibt nur einen menschlichen Sitz pro Rechner; bei Remote Play Together würden alle Gäste denselben Sitz steuern und dieselben geheimen Karten sehen. Der Couch-Modus ist also die Voraussetzung dafür, dass Remote Play Together überhaupt geht.
- **Empfehlung:** Jetzt nicht bauen. Nach dem Steam-Playtest (Phase 4) als „Couch-Modus“ mit Weiterreichen einplanen, wenn Tester danach fragen. Bis dahin deckt die Papierfassung das echte Offline-Spielen ab. LAN ohne Steam lohnt sich nicht.

## Was im Code schon passt

| Baustein | Stand | Bedeutung für den Couch-Modus |
| :--- | :--- | :--- |
| `HostSession` + `ClientSession` je Spieler | vorhanden | Jeder Sitz bekommt seine eigene Sicht, Befehle tragen den richtigen Absender. Keine Regel muss sich ändern. |
| `LoopbackNetwork` | vorhanden, Bots laufen darüber | Die Sitze hängen sich genauso dran wie Bots. Mischung aus Menschen und Bots geht (z. B. 2 Menschen + 1 Bot). |
| `StateJson.ViewFor` schwärzt je Spieler | vorhanden | Auftrag, Geheimziele, Ausreden-Auswahl, Joker, Chaos-Karten und Wetten sind schon pro Spieler getrennt. |
| `MatchHud` | baut alles um `_match.MyId` | Muss auf einen wechselnden „aktiven Sitz“ umgestellt werden, und „Deine Karten“ dürfen nicht dauerhaft offen stehen. |
| Phasenzeiten | Draft 20 s und Aufstellung 10 s fest in `PleaTiming`, Raten/Review in `MatchSettings` | Draft und Raten brauchen im Couch-Modus „bis alle durch sind“ statt Timer. |
| Stimme | nur über Steam | Am Tisch nicht nötig. Wortzähler (Techno-Bunker), Funk, Zoo-Pitch und Megafon fallen weg; der Petz-Knopf bleibt. |

## Wo geheime Infos auftauchen

| Phase | Geheim für | Wie oft pro Runde (5 Spieler) |
| :--- | :--- | :--- |
| Draft | Ausrede wählen (1 aus 2), Geheimziel, Chaos-Karte in der Afterhour | 4 Gäste |
| Draft | Auftrag (Bann + Pflicht) | Türsteher |
| Draft | Codewort im Geheimbund-Keller | Türsteher + 1 Eingeweihter |
| Partie-Start | Joker | jeder einmal |
| Plädoyer | Live-Wette (bis zum Stempel verdeckt) | 3 wartende Gäste je Plädoyer |
| Plädoyer | Joker/Chaos zünden, Petzen | jederzeit, mehrere gleichzeitig |
| Raten | Auftrag raten (1 aus 3) | 2 bis 3 abgewiesene Gäste |

Die Live-Wetten sind der härteste Fall: Sie passieren während jedes Plädoyers, bei mehreren Leuten gleichzeitig.

## Lösungen im Vergleich

| Lösung | Wie | Stärken | Schwächen | Urteil |
| :--- | :--- | :--- | :--- | :--- |
| **A Weiterreichen** | Bildschirm zeigt „Gib an Anna weiter“. Anna hält eine Taste, solange sie schaut; loslassen deckt zu. Dann wählt sie und reicht weiter. | Geht mit Maus und Tastatur, Laptop auf dem Tisch, keine Zusatzgeräte. Spieler kennen das aus Brettspiel-Apps. | Langsam: Draft ca. 60 bis 75 s statt 20 s. Am großen Fernseher schauen alle mit. | **Basis**, für Draft, Joker, Codewort und Raten. |
| **B Augen-zu-Phasen** | Wie beim Werwolf: „Alle außer Ben Augen zu“, Ben schaut auf den Fernseher. | Geht auch am Fernseher. | Verlässt sich auf Ehrlichkeit, noch langsamer, nervt bei jeder Runde. | Nur als Hinweistext neben A. |
| **C Controller je Sitz** | Jeder Spieler hat ein Gamepad. Godot unterscheidet Geräte über den Geräte-Index. | Gleichzeitige Eingaben ohne Gedränge: Wetten, Joker, Petzen während des Plädoyers. Passt zu Remote Play Together, wo Gäste eigene Controller mitbringen. | Hilft nicht beim Verbergen, alle sehen denselben Bildschirm. Viele haben keine 5 Controller. | **Zusatz** für Eingaben, nicht für Geheimnisse. |
| **D Handy als zweiter Bildschirm im eigenen WLAN** | Das Spiel startet selbst einen kleinen Webserver, Handys öffnen eine Seite per QR-Code. | Beste Lösung fürs Verbergen und für gleichzeitige Eingaben. Braucht **keinen eigenen Server und keine laufenden Kosten**, nur ein WLAN ohne Internet. | Zweiter Client in HTML/JS, Firewall-Abfrage unter Windows, Handy-Akku, mehr Testaufwand. Etwa 8 bis 12 Tage zusätzlich. | Bei E-12 abgelehnt. Die Begründung dort („Server, laufende Kosten“) trifft auf diese Form aber nicht zu; falls der Couch-Modus gut ankommt, lohnt ein zweiter Blick. |
| **E Papier-Hybrid** | Geheime Karten liegen gedruckt auf dem Tisch, das Spiel zeigt Straße, Timer und Punkte. | Kaum Code, verbindet sich mit dem Kartenspiel-Thread. | Wertung von Auftrag und Zielen muss jemand eintippen, Workshop-Karten gehen nicht. | Eher Sache des Kartenspiels. |

### Vorschlag für die Live-Wetten

Verdecktes Wetten nach jedem Plädoyer per Weiterreichen würde das Spiel ausbremsen. Zwei Wege:

1. **Ohne Controller:** Im Couch-Modus wetten alle offen. Nach dem Plädoyer zeigt jeder gleichzeitig Daumen hoch oder runter, einer tippt die Reihe ein (eine Zeile mit einem Schalter je Sitz). Kostet ein paar Sekunden, macht am Tisch sogar Spaß.
2. **Mit Controllern:** Wette wie online verdeckt per Knopf, während das Plädoyer läuft.

Joker, Chaos-Karten und Petzen funktionieren ohne Controller über eine Sitz-Leiste: Wer etwas zünden will, ruft es laut, tippt auf seinen Namen und hält kurz die Aufdeck-Taste.

## Nötige Änderungen und Aufwand

| # | Was | Wo | Tage |
| :--- | :--- | :--- | :--- |
| 1 | Mehrere lokale Sitze: N `ClientSession`s am Loopback, Namen eingeben, Sitze mit Bots auffüllen, aktiver Sitz | `game/src/Match/LocalMatch.cs`, neues Startmenü bzw. `--couch=N` | 1,5 |
| 2 | Oberfläche: „Deine Karten“ standardmäßig zu, Weiterreich-Bildschirm mit Halten-zum-Aufdecken, private Schritte je Phase der Reihe nach (Draft, Joker, Codewort, Raten) | `game/src/UI/MatchHud.cs`, neue `PassScreen` | 3 |
| 3 | Kern: Couch-Einstellung in `MatchSettings` (Draft und Raten ohne Timer bzw. bis alle fertig, offene Wetten nach dem Plädoyer), mit xUnit-Tests | `core/Match/MatchSettings.cs`, `MatchEngine.cs`, `core/Round/PleaTiming.cs`, `StateJson.cs` | 1 |
| 4 | Sitz-Leiste für Joker, Chaos, Petzen und offene Wetten während des Plädoyers | `MatchHud.cs` | 1 |
| 5 | Ohne Stimme: Wortzähler, Funk, Zoo und Megafon im Couch-Modus aus, Hinweis „Sprecht einfach laut“ | `StreetPresenter.cs`, `Game.cs` | 0,5 |
| 6 | Karriere und Ergebniskarte je Sitz (oder im Couch-Modus aus), Texte DE/EN in `texts.csv` | `CareerStore.cs`, `ResultCardView.cs`, `game/locale/texts.csv` | 1 |
| 7 | Tests: Spieltest `couch` (UI-Durchlauf mit 4 Sitzen + 1 Bot), Screenshots je Phase | `game/src/Testing/`, `tools/spieltests.sh` | 1,5 |
| | **Summe Couch-Modus mit Weiterreichen** | | **9,5** |
| 8 | Optional: Controller je Sitz (Zuordnung per „Drück A“, verdeckte Wetten per Knopf, Bedienung ohne Maus) | Input-Map, `MatchHud.cs` | +2 |
| 9 | Optional: Remote Play Together sauber anbinden (Gäste-Eingaben den Sitzen zuordnen über `ISteamRemotePlay`; ob die eingebaute Steamworks.NET-Version das schon kann, ist ungeprüft) | `game/src/Net/` | +1 bis 2 |

Nicht nötig: neue Regeln, neues Protokoll, Änderungen an den Karten-Daten. Sebastian braucht einen Abend mit 4 bis 5 Leuten vor einem Bildschirm zum Testen.

## Zeitbudget mit Weiterreichen

| Schritt | Online | Couch (5 Spieler, geschätzt) |
| :--- | :--- | :--- |
| Draft | 20 s | 60 bis 75 s (5 × 12 bis 15 s) |
| Wetten je Plädoyer | während des Plädoyers | + 5 s offen nach dem Plädoyer |
| Raten | 15 s | 25 bis 35 s (2 bis 3 abgewiesene Gäste) |
| **Mehr pro Runde** | | **ca. 1 bis 1,5 min** |

Bei 5 Runden sind das 6 bis 8 Minuten zusätzlich, also eher 30 als 25 Minuten pro Partie. Das ist vertretbar, aber spürbar.

## LAN ohne Steam (kurz)

- `EnetTransport` gibt es schon (heute nur für Tests). Dazu kämen IP-Eingabe oder LAN-Suche per UDP-Broadcast, eine Lobby ohne Steam-Namen und Tests: **ca. 4 bis 5 Tage**.
- Stimme bräuchte eine eigene Lösung ohne Steam: **+4 bis 6 Tage**. Im selben Raum ist sie unnötig.
- Host-Wechsel geht über ENet nicht (Stern). Fällt der Host aus, ist die Partie vorbei.
- Jeder braucht einen eigenen PC mit eigener Kopie. Das ist kein Spielen an einem Rechner und betrifft nur LAN-Partys, eine kleine Zielgruppe.
- **Urteil:** lohnt sich nicht. Steam selbst läuft auch im Offline-Modus; das Spiel gegen Bots startet schon heute ohne Steam.

## Empfehlung

1. **Jetzt nichts bauen.** Für echtes Offline-Spielen reicht vorerst die Papierfassung.
2. **Konzept 8 korrigiert (11.12.2026):** Remote Play Together steht dort jetzt als Ziel, das am Couch-Modus hängt (E-17).
3. **Nach dem Steam-Playtest (Phase 4)** den Couch-Modus mit Weiterreichen und offenen Wetten bauen (ca. 2 Wochen inkl. Tests), wenn Tester danach fragen. Controller und Remote Play Together gleich mitnehmen, dann sind es eher 12 bis 13 Tage. Der Steam-Tag „Remote Play Together“ ist für ein Partyspiel ein gutes Verkaufsargument.
4. **Handy-Variante (D)** erst danach neu bewerten. Sie wäre ohne eigenen Server machbar; E-12 wurde unter einer anderen Annahme abgelehnt.

## Quellen

- Code: `core/Net/HostSession.cs`, `ClientSession.cs`, `LoopbackNetwork.cs`, `StateJson.cs` (`ViewFor`), `core/Match/MatchSettings.cs`, `core/Round/PleaTiming.cs`, `game/src/Match/LocalMatch.cs`, `game/src/UI/MatchHud.cs`, `game/src/Net/EnetTransport.cs`
- [Steam Remote Play](https://store.steampowered.com/remoteplay), [ISteamRemotePlay (Steamworks-Doku)](https://partner.steamgames.com/doc/api/ISteamRemotePlay), [Godot: Controller und Gamepads](https://docs.godotengine.org/en/4.5/tutorials/inputs/controllers_gamepads_joysticks.html)
