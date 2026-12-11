# Digitaler Prototyp: Stand und Annahmen

**Stand:** 7. Dezember 2026 · gehört zu Phase 1 im [Umsetzungsplan](UMSETZUNGSPLAN.md)

## Was im Kern schon läuft

Alles in `core/`, ohne Godot, mit xUnit getestet (Abdeckung des Kerns 98 %).

| Plan | Was | Wo |
| :--- | :--- | :--- |
| 1.9 | Partie mit Akten, Türsteher-Reihenfolge, Club-Wechsel und Runden-State-Machine mit Timern | `core/Match/MatchEngine.cs`, `core/Round/RoundPhase.cs` |
| 1.11 (Kern) | Austeilen: Rolle, 1 aus 2 Ausreden, Geheimziel, Auftrag passend zum Club, Joker zu Beginn, Chaos-Karte in der Afterhour | `MatchEngine.StartRound` |
| 1.12 (Kern) | Live-Wetten, Urteil, Auftrag raten, Ziele bestätigen, Beschwerde, Publikumsliebling, Punkte, VIP | `MatchEngine`, `core/Scoring/` |
| 1.10 | Zustand als JSON-Snapshot nach jeder Änderung, geschwärzt je Spieler, Nachfolge-Liste für den Host | `core/Match/MatchState.cs`, `core/Net/StateJson.cs` |
| 1.1 (Kern) | Netz-Schnittstelle für bis zu 8 Peers, Loopback für Tests, Protokoll, Host- und Client-Sitzung | `core/Net/` |
| 1.1 (ENet) | ENet-Transport im Spiel, Stern-Topologie mit Handshake über die Peer-ID | `game/src/Net/EnetTransport.cs` |
| 1.5 | Clubstraße als Greybox aus Code: Fassade, Stahltür, Spotlight, Neonschild, Kordel, Schlange mit 7 Plätzen, Türsteher doppelt so groß, Club-Bass mit Tür-Tiefpass 240 Hz ↔ 20 kHz in 0,2 s (Platzhalter-Synth) | `game/src/World/`, `game/src/Door/`, `game/src/Audio/` |
| 1.11, 1.12 (Spiel) | Spielbare Partie gegen Bots: lokaler Host über dieselbe Host-Sitzung wie später mit Steam, Oberfläche für Karten, Ausrede, Wetten, Joker, Urteil, Raten, Abstimmen, Punkte und VIP; die Straße zeigt Schlange, Spotlight, Türsteher und Tür | `game/src/Match/`, `game/src/UI/MatchHud.cs`, `game/src/World/StreetPresenter.cs` |
| 1.12, 1.16 (Effekte) | Glücksrad beim Draft, Stempel beim Urteil mit Kamera-Stoß, Megafon in der Peak-Time (Bus mit Bandpass, Verzerrung und 85-ms-Slapback, Trichter am Türsteher; die Stimme hängt sich mit 1.3 dran) | `game/src/UI/DraftWheel.cs`, `StampOverlay.cs`, `game/src/Audio/Megaphone.cs` |
| 1.18 (Grundform) | Netz-Test: Host und Bots spielen über echtes ENet auf 127.0.0.1 eine ganze Partie | `game/src/Testing/NetTest.cs`, `bash tools/spieltests.sh netz` |
| 1.1 (Steam) | Steam-Transport über Steam Networking Messages mit Valve-Relay, Peer-ID = SteamID, je ein Steam-Kanal für Spiel und Stimme; Peers sind die Lobby-Mitglieder | `game/src/Net/SteamTransport.cs` |
| 1.2 | Steam-Lobby nur für Freunde, bis 8 Plätze, Besitzer = Host; Einladen über das Overlay, Beitritt per Lobby-ID oder angenommener Einladung; Lobby-Fenster mit „Bot dazu“ und „Starten“. Host und Clients laufen über dieselbe Host- und Client-Sitzung wie gegen Bots, Bots kommen über Loopback daneben (`MuxTransport`) | `game/src/Net/SteamLobby.cs`, `SteamMatchSetup.cs`, `game/src/UI/LobbyPanel.cs`, `core/Net/MuxTransport.cs` |
| 1.3, 1.4 | Voice-Spike: Steam nimmt auf und komprimiert, Pakete gehen unzuverlässig an alle, je Sprecher ein `AudioStreamGenerator` auf eigenem Bus mit Hard-Limiter (−3 dB, Schreischutz). Der Lip-Sync-Pegel aus dem RMS (−45 bis −15 dBFS) öffnet den Kiefer (`jaw_pivot`). Der Türsteher spricht in der Peak-Time über den Bus „Megaphone“ | `game/src/Voice/` |
| 1.4 (Noise-Gate) | Gate auf der Sendeseite: ein Paket geht nur raus, wenn sein Pegel nach der Anhebung über −36 dBFS liegt. Zum Öffnen muss es 60 ms am Stück darüber bleiben (ein Tastenanschlag ist kürzer), die Pakete dieser Anlaufzeit werden nachgeschickt; danach 200 ms Haltezeit. Schwelle per `--voice-gate=<dB>` | `core/Voice/VoiceGate.cs`, `game/src/Voice/VoiceChat.cs` |
| 1.4 (Mikro-Modus) | Entscheidung Sebastians (07.12.2026): Mikro standardmäßig offen mit Noise-Gate, Push-to-Talk in der Lobby umschaltbar (Taste V, gespeichert in `user://settings.cfg`, Abschnitt `voice`). Bei Push-to-Talk ohne Gate; nach dem Loslassen wird der Rest des Satzes noch abgeholt. Im HUD steht dann „V halten zum Sprechen“ bzw. „Mikro an“. Schalter `--push-to-talk` und `--open-mic` überschreiben die Datei | `core/Voice/MicMode.cs`, `game/src/Settings/VoiceSettings.cs`, `game/src/Voice/VoiceChat.cs`, `game/src/UI/LobbyPanel.cs` |
| 1.15 (Techno-Bunker) | Wortzähler „n/3 Wörter“ über dem Türsteher, solange ein Gast vorspricht; zählt grob Sprechstöße aus dem Pegel (keine Spracherkennung, Konzept 8) und wird rot über 3. Gäste melden Verstöße weiter mit dem Petz-Knopf. Nur in Steam-Partien, weil er die Stimme braucht | `core/Voice/SpeechBursts.cs`, `game/src/World/StreetPresenter.cs` |
| 1.15 (Seniorentanztee) | Petz-Knopf mit Tröte und „Gepetzt!“ über dem Gemeldeten (in jedem Club, weil der Knopf überall gilt); −1 wie bisher in der Wertung | `game/src/Audio/Sfx.cs`, `game/src/World/StreetPresenter.cs` |
| 1.15 (Raumstation-Lounge) | Alle Stimmen über den Bus „Radio“ (300 bis 3400 Hz, Lofi-Verzerrung), Rausch-Squelch nach jeder Sprechphase (400 ms Ruhe). Megafon geht vor Funk. Zum Anhören `--voice-echo-test=funk` | `game/src/Audio/Radio.cs`, `game/src/Voice/VoiceChat.cs` |
| 1.17 | Steam-Timeline: Markierungen bei Urteil (Clip-Vorschlag ab 20 s vor dem Stempel), Enthüllung, gezündeter Karte, Petzen und VIP (Clip-Vorschlag); Spielmodus Lobby/Partie und Zustandszeile „Runde n/m · Club“. Nur in Steam-Partien | `core/Clips/TimelineMarkers.cs`, `game/src/Clips/SteamTimelineRecorder.cs` |
| 1.18 | Chaos-Bot-Test `--test-lobby[=N]` (Spieltest `chaos`): Host und 5 Clients über ENet, zwei Nächte mit Revanche (12 Runden), jeder dritte Zug ein zufälliger Unsinnsbefehl, dazu Müllpakete. Jede aktuelle Client-Sicht muss genau der geschwärzten Host-Sicht entsprechen. Dafür neu: Revanche in derselben Lobby (`HostSession.Start` nach Ende der Nacht, `MatchState.Night`) | `core/Match/ChaosBot.cs`, `game/src/Testing/ChaosTest.cs` |
| 1.6 | Blockbench-Blockouts: Gast-Grundkörper (1,72 m, Kleidung in der Spielerfarbe), Türsteher (3,6 m), Stahltür, drei Hüte (Zylinder, Kappe, Partyhut). Sockets `head`, `jaw_pivot`, `hat_socket`, `glasses_socket`, `hand_socket`. Straße und Partie nutzen sie, fehlt eine Datei, steht die Greybox da | `art/blockbench/`, `game/assets/models/`, `game/src/Avatars/Avatar.cs`, `game/src/World/Ps1Model.cs` |
| 3.6 | Reconnect und Host-Migration: Wer die Verbindung verliert, bleibt als „Auf Toilette“ (halb durchsichtig) in der Schlange, sein Plädoyer wird übersprungen, und er kann mit derselben ID zurückkommen. Der Host schickt nach jeder Änderung den ungeschwärzten Zustand an den nächsten in der Nachfolge-Liste. Fällt er aus, rechnen alle mit derselben Liste den Nachfolger aus; der übernimmt, die anderen melden sich bei ihm neu an, die Steam-Lobby geht an ihn über. Fällt der Türsteher vor dem Stempel aus, zählt die Runde 0 und wird am Ende der Nacht einmal nachgeholt (E-14 a, entschieden 10.12.2026) | `core/Net/HostSession.cs`, `ClientSession.cs`, `MatchEngine.SetAway/TakeOver`, `game/src/Match/LocalMatch.cs` |
| 3.7 | Chaos mit Abbrüchen: xUnit-Test mit Loopback, in dem Gäste und Host zufällig rausfliegen und zurückkommen (6 Seeds, 4 bis 8 Spieler, bis zu 3 Host-Wechsel pro Nacht); im Spieltest `chaos` reißen über echtes ENet Client-Verbindungen ab und kommen zurück. Host-Wechsel über ENet geht nicht, weil ENet ein Stern ist; über Steam reden alle direkt miteinander | `tests/…/ConnectionTests.cs`, `game/src/Testing/ChaosTest.cs` |
| 3.8 | Lobby-Schutz: Stumm, Melden und (nur Host) Rauswerfen in Lobby und HUD. Rausgeworfene kommen in dieser Lobby nicht wieder rein, auch nach einem Host-Wechsel, und werden nie Host; ihre Stimme spielt niemand mehr ab. Melden schreibt eine Notiz nach `user://meldungen/` und öffnet das Steam-Profil im Overlay (dort sind Melden und Blockieren von Steam). Schreischutz bei jedem Empfänger: Ist ein Sprecher über 1,5 s Sprechzeit zu 60 % über −6 dBFS, wird er 15 s lang auf 25 % gedrosselt und trägt ein Heiser-Pflaster | `core/Voice/ScreamGuard.cs`, `game/src/Safety/PlayerSafety.cs`, `game/src/World/HoarsePatch.cs` |
| 3.4 | Clubstraße mit Lighting-Presets: Jeder der 8 Clubs hat in `game/data/clubs/looks.json` Schild- und Röhrenfarbe, Türspot, Umgebungslicht, Nebel und Flackern (nur Palettenfarben, geprüft in xUnit). Neonschild über der Tür aus Trägerplatte, leuchtender Schrift (Kurzform DE/EN), Röhrenrahmen und Symbol aus Röhrenstücken (Blitz, Tasse, Planet, Pfote, Schlüsselloch, Herz, Ballon, Stern); das Schild färbt die Wand. Beim Stempel grüner Blitz im Türspalt, wenn jemand reinkommt, sonst glüht der Türspot rot nach. Ansehen: `--screenshot=bild.png --club=club.secret_cellar` | `core/Clubs/ClubLook.cs`, `game/src/World/NeonSign.cs`, `game/src/World/ClubStreet.cs`, [ART-BIBLE.md](ART-BIBLE.md) |
| 3.5 | 200 Karten (Entwurf): 90 Rollen, 60 Ausreden, 26 Geheimziele, 18 Aufträge, 6 Joker. Grunddeck frech, ab 16 (E-16); 12 Karten sind nicht stream-safe. Neue Rollen nutzen die Props aus 3.2. Ideen der Testgruppe laufen über [cards/IDEEN.md](cards/IDEEN.md) (E-15) | `game/data/decks/` |
| 4.2 | Verbindungs-Log ohne Server: Beitritt, Abgang, Steam-Abbruchgrund (`m_eEndReason` und Debug-Text), fehlgeschlagenes Senden, alle 15 s Ping und Qualität je Mitspieler, „Auf Toilette“ und zurück, Host-Wechsel, Rauswurf. Knopf „Verbindungs-Log speichern“ in der Lobby und nach der Nacht; beim Beenden landet der Stand in `letzte-sitzung.txt`. Statt Steam-IDs stehen „Ich“, „P1“, „P2“ … drin, Namen gar nicht | `core/Diagnostics/ConnectionLog.cs`, `game/src/Diagnostics/NetLog.cs`, Ordner `user://verbindungslog/` |
| 2.2 | Aufnahme-Hilfen für den Clip-Test, Start mit `--aufnahme`, für Shorts dazu `--hochformat` (Fenster 540 × 960, Kamera hält die Breite). Karten-Overlay oben mit Name, Rolle und Ausrede des Gastes, der gerade vorspricht (F9 an/aus). Kamera fährt beim Plädoyer näher an die Tür und beim Urteil nah auf Türsteher und Gast. F10 blendet die Oberfläche aus, damit die eigenen Karten und das Geheimziel nicht im Clip landen. Aufnehmen mit OBS oder der Steam-Aufnahme. Spieltest `ui-aufnahme` | `game/src/Clips/RecordingAids.cs` |
| 5.1 (Zoo) | Alle Gast-Stimmen über den Bus „Zoo“ mit Pitch-Shift (Faktor 1,19, etwa drei Halbtöne höher), der Türsteher bleibt normal, das Megafon geht vor. Nur Tier-Rollen wie bisher. Zum Anhören `--voice-echo-test=zoo` | `game/src/Audio/Zoo.cs`, `game/src/Voice/VoiceChat.cs` |
| 5.1 (Geheimbund-Keller) | Ein zufälliger Gast hat das Codewort auf seiner Rollenkarte (12 Codewörter in `clubs.json`, Schlüssel `codewords`). Türsteher und Eingeweihter sehen es, die anderen erst in der Review. Sagt ein Gast es beim Plädoyer, drückt der Türsteher „Codewort gehört (stumm)“; das Plädoyer läuft weiter, und erst mit dem Urteil sehen alle, dass der Gast drin ist, zusätzlich zu den Plätzen (E-06 a, entschieden 10.12.2026; stumm seit 11.12.2026, damit die Gäste dahinter das Wort nicht mitbekommen). Belauschen ist erlaubt: Es zählt, wer es sagt | `MatchEngine.ConfirmCodeword`, `core/Match/MatchState.cs`, `game/src/UI/MatchHud.cs` |

Geprüft wird unter anderem: Partien mit 3 bis 8 Spielern laufen allein über die Timer bis zur Siegerehrung. Über das Loopback-Netz und über echtes ENet spielen 3 bis 8 Bots eine ganze Partie und kennen dabei nur ihre eigene geschwärzte Sicht. Der größte Snapshot liegt bei 8 Spielern um 7,2 KB, also knapp unter dem Ziel von 8 KB. Wird es enger, kommen die Ergebnisse vergangener Runden aus dem Snapshot heraus.

Auf dem Spiele-PC mit Steam geprüft (7. Dezember 2026): Steam startet mit App 480, die Lobby entsteht, und als Steam-Host läuft mit zwei Bots eine ganze Partie (Spieltest `steam`). Im Echo-Test hört Sebastian sich selbst (über Lautsprecher), der Lip-Sync-Balken läuft mit. Zuerst war die Stimme leise (Sprache kommt von Steam um −39 dBFS) und verzögert. Deshalb hebt jetzt jeder Sprach-Bus um 12 dB an, vor dem Limiter, und die Wiedergabe staut höchstens 0,15 s auf. Danach klang es besser. Wichtig: Steam nimmt das Mikro aus den eigenen Steam-Einstellungen (Sprache), nicht das Windows-Standardgerät. Mit Kopfhörer und über das Netz prüft es 1.8.

**Noise-Gate (7. Dezember 2026):** Nach der Anhebung um 12 dB kamen Tastaturgeräusche mit. Im Echo-Test-Log (`VOICE-ECHO … Gate …`) zeigt sich: In Stille schickt Steam gar nichts, leise Reste nach Geräuschen liegen bei −50 bis −71 dBFS und bleiben zu. Läuft der Echo-Test über Lautsprecher, koppelt die eigene Wiedergabe zurück ins Mikro (dauerhaft um −25 dBFS); zum Messen deshalb mit Kopfhörer oder mit `--audio-driver Dummy`. Tippen selbst ist noch nicht gemessen, nur in den xUnit-Tests nachgestellt. Schneidet das Gate Sprache ab, Schwelle mit `--voice-gate=-42` senken.

**Figuren (1.6):** Arbeitsannahme, bis Rollenkarten Props tragen: Der Hut hängt am Platz in der Spielerliste (Zylinder, Kappe, Partyhut, ohne). Der Türsteher wechselt jede Runde; die Figur tauscht dann den Körper, der Hut bleibt nur bei Gästen. Modelle blicken nach +Z zur Straße, 16 Blockbench-Einheiten = 1 m.

Noch offen für Woche 1 und 2: der Test mit einem zweiten Steam-Konto (1.8, Client-Weg, Stimme über das Netz, Megafon beim Mitspieler). Ein Bild der Straße erzeugt `--screenshot=pfad.png` (braucht einen Renderer, in der Cloud mit `xvfb-run` und `--rendering-driver opengl3`).

## Spielen

Ohne Testschalter startet das Spiel direkt eine Partie gegen Bots: `--players=N` (3 bis 8, Standard 5), `--seed=N`, `--lang=de|en`. Du bist Host und spielst einen Platz, die Bots warten ein paar Sekunden, bevor sie handeln. Spieltest `ui` spielt so eine Partie nur über die Knöpfe durch; mit `--shots=ordner` und Renderer entsteht ein Bild je Phase.

**Über Steam** (der Steam-Client muss laufen; App-ID 480 „Spacewar“, bis das Partnerkonto eine eigene liefert):

- `--steam-host [--bots=N]`: Lobby anlegen, das Steam-Overlay zum Einladen geht auf. Im Lobby-Fenster stehen die Lobby-ID zum Kopieren, „Freunde einladen“, „Bot dazu“ und „Starten“ (ab 3 Plätzen).
- `--steam-host --public [--lobby-lang=de|en] [--lobby-age=16|safe]`: öffentliche Lobby (5.5). Sie hängt Sprache und Alter aus; ohne Angabe gelten die Spielsprache und „ab 16“ (E-16). Bei „safe“ spielt der Host nur mit dem Stream-Safe-Deck.
- `--twitch=KANAL` (lokal oder als Steam-Host): Streamer-Modus (5.4). Der Host liest den Twitch-Chat des Kanals anonym und nur lesend über IRC (TLS, `irc.chat.twitch.tv:6697`, ohne Server). In der Review wählt der Chat mit `!1` bis `!7` den Publikumsliebling; die Nummer ist der Platz in der Schlange, jeder Zuschauer hat eine Stimme, eine neue ersetzt die alte. Die Spieler stimmen dann nicht ab, der Zwischenstand steht im HUD. Arbeitsannahme nach Konzept 12 (Tabelle): Der Streamer-Modus spielt mit dem Stream-Safe-Deck.
- `--steam-browse`: Liste der öffentlichen Lobbys mit Filter nach Sprache (Start: Spielsprache) und Alter, „Beitreten“ je Lobby und „Öffentlich hosten“ mit den gewählten Filtern. Gezeigt werden nur Lobbys mit gleicher Spielversion und freiem Platz, vollere zuerst. Unter App 480 tauchen bei Steam auch fremde Lobbys auf; das Spiel filtert sie über den Schlüssel `khnr` aus.
- `--steam-join=LOBBYID`: der Lobby beitreten. Oder mit `--steam` starten und die Einladung im Overlay annehmen. Mit App 480 startet Steam bei einer Einladung nicht dieses Spiel, es muss also schon laufen.
- `--no-voice`: ohne Stimme. `--voice-echo-test` spielt die eigene Stimme ohne Netz zurück (Kopfhörer auf), `--voice-echo-test=megafon` über den Megafon-Bus.
- Spieltest `steam` (`tools\spieltests.ps1 steam`, nicht im Standardlauf): Steam starten, Lobby anlegen, als Steam-Host mit zwei Bots eine ganze Partie spielen.

## Phasen einer Runde

Die fünf Phasen aus Konzept 3.3 sind im Code feiner geteilt, damit jede Phase genau eine Sache abwartet:

| Konzept | Code | Endet |
| :--- | :--- | :--- |
| 1. Karten-Draft (20 s) | `Draft` | wenn alle gewählt haben oder nach 20 s (dann gilt die erste Ausrede) |
| 2. Aufstellung (10 s) | `LineUp` | nach 10 s |
| 3. Plädoyer | `Plea`, einmal je Gast | Türsteher oder Gast beendet, sonst nach 60/45/35 s |
| 4. Urteil | `Verdict` + `Stamp` (5 s) | Türsteher wählt; nach 30 s ohne Wahl lost das Spiel |
| 5. Enthüllung und Abrechnung | `Guess` (15 s) + `Review` (30 s) | wenn alle getippt haben bzw. nach Ablauf |

Der Host kann jede Phase sofort beenden (`Advance`), das hilft beim Papier-Test und in Tests.

## Arbeitsannahmen (bitte bestätigen oder ändern)

Diese Punkte regelt das Konzept nicht genau. Ich habe sie so umgesetzt, damit nichts hängen bleibt; jede ist eine Zeile im Code.

1. **Peak-Time (E-03, entschieden 10.12.2026):** alle Punkte der Runde doppelt, auch Minuspunkte und die des Türstehers.
2. **Beschwerde (E-04, entschieden 10.12.2026):** zählt nur, wenn der Auftrag eine Gruppen-Regel hat, und braucht die Mehrheit der abgewiesenen Gäste. Dann „Gefeuert!“, keine zusätzliche −1. **Noch nicht umgesetzt:** Jeder Spieler hat nur eine Beschwerde pro Partie; eine Ja-Stimme verbraucht sie, die Mehrheit zählt unter den Abgewiesenen, die noch eine haben (Konzept 6.2).
3. **Gefeuert:** Der Türsteher bekommt in dieser Runde 0 Türsteher-Punkte, auch keinen Bestechungspunkt. Die Praktikanten-Weste gilt in der nächsten Runde.
4. **Geheimziel:** erfüllt, wenn mehr Ja- als Nein-Stimmen kommen (alle außer dem Gast selbst stimmen ab, auch der Türsteher).
5. **Publikumsliebling:** Bei Gleichstand bekommen alle mit den meisten Stimmen +1. Ohne Stimmen gibt es keinen.
6. **Petz-Button (geändert 11.12.2026):** Jeder darf jeden nur einmal pro Runde melden. −1 gibt es erst, wenn mehr als die Hälfte der übrigen Spieler denselben Spieler gemeldet hat; der Knopf zeigt, ab wie vielen Meldungen es zählt. In Runde 1 gilt keine Hausregel, dort gibt es keinen Knopf.
12. **Punkte nach der externen Prüfung (11.12.2026):** Live-Wetten nur noch „kommt rein“, je Gast so viele Tipps wie Plätze. Türsteher +2 fürs Einhalten und +1, wenn höchstens die Hälfte der Abgewiesenen richtig rät. Der Bann geht vor: Das Urteil darf weniger Gäste reinlassen, wenn alle übrigen unter einen Tag-Bann fallen oder der Bann ein Gruppen-Bann ist. Die zweite Chance gibt es einmal pro Runde. Die Werte sind geschätzt und werden im Playtest nachgestellt.
7. **VIP:** Bei Punktgleichstand nach der Partie gibt es mehrere VIPs.
8. **Joker:** nur als Gast zündbar, in der Aufstellung oder während der Plädoyers. Vordrängeln tauscht mit einem Gast, der noch wartet. Identitätsdiebstahl nimmt Rolle und Ausrede des direkten Vordermanns. Die Razzia liest zufällig Bann- oder Pflicht-Regel vor.
9. **Clubs:** Ohne Lobby-Einstellung wechseln die Prototyp-Clubs reihum (E-05 a). Seit 5.1 sind es die fünf aus E-07 (Techno-Bunker, Seniorentanztee, Raumstation-Lounge, Zoo, Geheimbund-Keller), entschieden 10.12.2026 wie E-05 a. Im „Zoo nach Feierabend“ gibt es nur Tier-Rollen.
10. **Türsteher weg (E-14 a, entschieden 10.12.2026):** Runde ohne Punkte, am Ende der Nacht einmal nachgeholt. Kommt er vorher zurück, spielt er die nachgeholte Runde; sonst fällt sie weg. Bots laufen auf dem Rechner des Hosts und stehen nach einem Host-Wechsel als „Auf Toilette“ da.
11. **Schreischutz:** Schwellen (−6 dBFS, 60 % von 1,5 s, 15 s Drossel) sind geschätzt, nicht gemessen.

## Figuren-Props (3.2, Hüte, Brillen, Accessoires)

Jeder Gast trägt Hut, Brille und Accessoire aus den `props` seiner Rollenkarte (`hat`, `glasses`, `accessory` in `game/data/decks/roles.json`). Die Dateien heißen `hat_<id>.glb`, `glasses_<id>.glb` und `accessory_<id>.glb` in `game/assets/models/`. Die Bibliothek hat 41 Hüte, 20 Brillen und 30 Accessoires; die Liste mit Slot und Namen DE/EN steht in `game/data/props/props.json` (`PropCatalog`). Hüte hängen am `hat_socket`, Brillen am `glasses_socket`, Handprops am `hand_socket` (Ursprung am Griff). Getragene Accessoires (Slot `body`: bow_tie, cape, gold_chain, pearls, scarf, start_number, tie, whistle, walker) sind in Körperkoordinaten gebaut (Ursprung am Fußpunkt, Blick nach +Z) und hängen an der Wurzel des Gast-Modells. Fehlt eine Datei, steht der Gast ohne dieses Prop da. Weil Identitätsdiebstahl die Rolle tauscht, wechseln die Props mit. Der Türsteher trägt keine Props.

**Körper (seit 07.12.2026):** Rollen mit `body` (14 Tier- und Essensrollen: banana, bedsheet, cucumber, flamingo, frog, goldfish, hamster, mummy, penguin, raccoon, robot, sheep, sloth, yeti) laden `body_<id>.glb` statt des Gast-Grundkörpers (`Avatar.SetBody`, in `props.json` als Art `body` mit Slot `root`). Jeder Körper hat dieselben Sockets wie der Gast (`head`, `jaw_pivot`, `hat_socket`, `glasses_socket`, `hand_socket`); Hut, Brille und Accessoire hängen an diesen Sockets, der Lip-Sync dreht seinen Kiefer. Würfel `kleidung_*` (Halstuch, Gürtel, Weste, Hemd, Badehose …) tragen die Spielerfarbe, damit zwei gleiche Tiere unterscheidbar bleiben. Fehlt die Datei, bleibt der Gast. Goldfisch (0,94 m) und Hamster (1,2 m) sind kleiner als der Gast. Getragene Accessoires (Slot `body`) sind für den Gast gebaut; auf Pinguin und Gurke sitzen Fliege und Krawatte, auf breiteren Körpern (Yeti, Schaf) können Kette oder Schal einsinken. Arbeitsannahme bis zum Playtest.

## Karrierelevel und Ergebniskarte (5.6)

- **Erfahrung pro Partie:** 20 fürs Mitspielen, 3 je Punkt, 15 für den VIP-Titel. Stufe 1 → 2 kostet 100 EP, jede weitere 25 mehr (`core/Progress/Career.cs`). Gespeichert in `user://career.json`; `--career-xp=N` setzt die Erfahrung für einen Start, ohne die Datei zu ändern.
- **Freischaltungen** in `game/data/progress/unlocks.json` (Farben aus der Palette): Stempel Laser (2), Schleim (4), Flammen (6); Kordeln Gold (3), Neon (5), Samt (8); Clubs Hochzeitsfeier (3), Kindergeburtstag (5), Superheldenbar (7). Freigeschaltete Clubs kommen beim Host zu den fünf Startclubs in die Rotation.
- **Stempel:** Jeder schickt seinen Stempel im Hello mit; beim Urteil zeigt der Rahmen den Stempel des Türstehers, die Schrift weiter grün (rein) oder rot (raus). **Kordel:** die des Hosts, an der Schlange.
- **Ergebniskarte** am Partie-Ende: Spitzname (VIP der Nacht, Charmebolzen, Stammgast vor der Tür, Gern gesehener Gast, Nachtschwärmer), Name, Rolle und Ausrede des besten Auftritts (meiste Punkte, dann reingekommen, dann der spätere), Punkte und Platz. „Ergebniskarte speichern“ legt ein PNG (1080 × 1080) unter `user://ergebniskarten/` ab. Fremde beste Auftritte sieht man erst am Ende (Snapshot-Grenze 8 KB).
- **Arbeitsannahmen:** Erfahrungswerte, Stufenkosten und Spitznamen sind geschätzt. Hüte und Brillen zum Freischalten (Konzept 10) fehlen noch, weil Props bisher von der Rollenkarte kommen und Spieler keine eigenen wählen.

## Deck-Editor und Workshop (5.3)

- **Start:** `--deck-editor`. Pakete liegen als JSON in `user://decks/<id>.json`, im Format der Deck-Dateien (Rollen mit Tags, Ausreden mit drei Notfall-Stichworten je Sprache, Geheimziele, jeweils DE und EN und `stream_safe`). Aufträge und Joker bleiben beim Grunddeck, weil sie Regeln tragen. Rollen aus Paketen haben keine Props.
- **Prüfung** vor dem Speichern (`core/Workshop/DeckPack.cs`): Längen wie im Karten-Linter, Tags aus `tags.json`, IDs, höchstens 150 Karten je Art und 64 KB. Eine Sperrliste wie `tools/karten_sperrliste.txt` gibt es im Spiel nicht; dafür kommt die Meldefunktion des Workshops.
- **Lobby:** „In meiner Lobby verwenden“ merkt das Paket in `user://decks/active.json`. Der Host schickt aktive Pakete (`PacksMessage`) an alle, bevor die erste Karte gezogen wird, auch an Nachzügler und nach einem Host-Wechsel. Paketkarten bekommen IDs wie `role.ws_<paket>_<karte>`. Protokollversion 6.
- **Steam Workshop:** Upload (`SteamUGC.CreateItem` und `SubmitItemUpdate`, Ordner mit `pack.json`) und das Einlesen abonnierter Pakete sind eingebaut, aber aus, solange das Spiel mit der Test-App 480 läuft. Der Knopf zeigt dann „Der Workshop kommt mit der eigenen Steam-App-ID“. Ungetestet, bis die App-ID da ist.

## Nicht im Prototyp

Laut Konzept bewusst später: eigener Clip-Exporter. Host-Wechsel und Wiederverbinden (E-14) sind seit 3.6 drin.
