# Werkzeuge der Spiele-Basis: Bewertung und Messung

**Stand:** 29. Dezember 2026. Verglichen sind die Bausteine und Prüfwerkzeuge der Spiele-Basis mit dem Code dieses Repos.
Aufwand: klein = unter einer Stunde, mittel = halber Tag, groß = mehrere Tage (geschätzt).

## 1. Urteil je Werkzeug

### Prüfwerkzeuge

| Werkzeug | Urteil | Grund | Aufwand |
| :--- | :--- | :--- | :--- |
| `leistung.py`, `Leistungsmessung.cs` | **übernehmen**, eingebaut | Das Spiel hatte keine Messung. Kopie in `tools/leistung.py` und `game/src/Testing/`, ergänzt um feste Szenen und Godot-Schalter | erledigt |
| `Spieltest.cs` | **übernehmen**, eingebaut | Rahmen für Messung, Bild und Bewegungsprüfung. Die älteren Tests behalten ihre Schalter | erledigt |
| `spieltests.py` | passt nicht | `tools/spieltests.sh` und `.ps1` können dasselbe, prüfen auch den Export und laufen in der CI | keiner |
| `TextFit.cs` | **übernehmen**, eingebaut | Läuft im Spieltest `ui` mit und meldet Fundstellen als Liste. Hat gleich einen Fehler gefunden (Abschnitt 5) | erledigt |
| `bildschirm_vergleich.gd`, `referenzen.yml` | später | Lohnt sich, wenn das Aussehen feststeht. Heute stehen trotz gleichem Startwert nicht immer dieselben Figuren in der Schlange | mittel |
| `telemetrie_auswertung.py` | später | Erst mit Testern sinnvoll. Das Spiel schreibt noch kein passendes Protokoll | mittel |
| `pruefpaket.py` mit Vorlage | später | Nützlich vor dem ersten öffentlichen Build. Schickt Bilder und Texte an fremde KI-Dienste, das entscheidet Sebastian | klein |

### Bausteine in C#

| Baustein | Urteil | Grund | Aufwand |
| :--- | :--- | :--- | :--- |
| `LatencyTransport` | **übernehmen**, eingebaut | Kopie in `core/Net/`. Zwei Abweichungen, siehe Kopf der Datei | erledigt |
| `INetTransport`, `LoopbackNetwork`, `MuxTransport`, `EnetTransport`, `SteamTransport`, `SteamNative`, `SteamService`, `SteamLobby`, `SteamWorkshop`, `PublicLobby` | schon da | Stammen aus diesem Spiel. Unterschiede sind Namen, Kommentare und Verallgemeinerungen | keiner |
| `ConnectionLog`, `NetLog`, `PlayerSafety` | schon da | wie oben | keiner |
| `MicMode`, `ScreamGuard`, `SpeechBursts`, `VoiceGate`, `VoiceChat`, `VoiceEchoTest` | schon da | wie oben | keiner |
| `TwitchChat` | schon da | Hier mit der Abstimmung für den Publikumsliebling | keiner |
| `NetStats` | später | Sekundenwerte helfen beim ersten Test über echtes Internet. Die Felder für Snapshots pro Tick passen nur zum Teil | klein |
| `ClientPrediction`, `RemoteInputBuffer`, `LagCompensation` | passt nicht | Für laufende Figuren und Schüsse. Hier schickt der Gast einzelne Befehle, der Host entscheidet | keiner |
| `ByteIo` | passt nicht | Das Protokoll ist JSON. Der größte Snapshot im Test hatte 7,6 KB | keiner |
| `StreamerPrivacy` | später | Namen im Streamer-Modus verbergen. Vorher klären, was das Konzept dazu will | klein |
| `Clips` (Kern und Godot), `PhotoMode`, `ReplayRecorder`, `StreamOverlay`, `SteamMarkers` | später | Laut `PROTOTYP.md` ist ein eigener Clip-Exporter bewusst nicht im Prototyp. Aufnahme-Hilfen gibt es schon | groß |
| `GameInfo` | passt nicht | Nur nötig, wenn man die Bausteine unverändert einbindet | keiner |
| `Greybox`, `Ps1Model`, `ps1*.gdshader` | schon da | In diesem Repo weiter ausgebaut | keiner |
| `Ps1Look` | passt nicht | Bündelt Einstellungen, die hier schon in `ClubStreet` und den Shadern stehen | keiner |

### Shader und Licht

| Baustein | Urteil | Grund | Aufwand |
| :--- | :--- | :--- | :--- |
| `spatial_regenringe` | **ausprobiert**, aus | Der Baustein ist deckend und würde die gemalten Pfützen ersetzen. Darum eine eigene additive Fassung darüber (Abschnitt 3) | erledigt |
| `spatial_kaustik`, `spatial_beschlagene_scheibe`, `spatial_welt_boden` | passt nicht | Kein Wasserbecken, keine Scheibe zum Wischen, kein Wiesenboden | keiner |
| Weitere Lichteffekte | passt nicht | Nebel, Glow und Tonwertkurve sind da, die gemalten Spiegelungen sind der günstige Ersatz. Die Messung gibt dafür auch keinen Spielraum (Abschnitt 2) | keiner |

### Bausteine in GDScript

`einstellungen`, `barrierefrei`, `spielstand`, `errungenschaften`, `gamepad_zeiger`, `klang`, `telemetrie`: **passt nicht** als
Kopie, das Spiel ist in C# geschrieben. Als Vorbild später brauchbar: `errungenschaften` und `gamepad_zeiger` (Steam Deck),
je mittlerer Aufwand.

### Vorschläge der Basis vom 29.12.2026

| Vorschlag | Urteil | Grund |
| :--- | :--- | :--- |
| V1 Skills zu Leistung und Shadern | schon da | Liegt im Plugin, nicht im Repo |
| V2 godot-ai 4.6.8 | später | Macht Sebastian für alle Spiele zusammen |
| V3 fontTools | passt nicht | Nur zum Zuschneiden großer Schriften |
| V4 Bildbewertung | **übernehmen** | [BILDBEWERTUNG-2026-12-29.md](BILDBEWERTUNG-2026-12-29.md) |
| V5 Leistungsgrenzen | **übernehmen** | Als Startwerte in Abschnitt 2 |
| V6 Effekte in drei Schritten | später | Für Stempel und Tür ein guter Maßstab, ändert aber das Bild |
| V7 Normal-Maps, V9 Wetter in Blender | passt nicht | Kein bewegtes 2D-Licht, kein Wetter-Export nötig |
| V8 Shader und pixelfx | teils | Nur die Regenringe, siehe oben |
| V10 zwei Regeln für neue Projekte | passt nicht | Gilt für neue Spiele |

### Wo die Vorbewertung abwich

- Regenringe: Der Baustein ließ sich nicht einfach auflegen, weil er deckend zeichnet.
- `leistung.py`: Schalter des Spiels, Grafikkarte und Auflösung ließen sich nicht mitgeben. Das ist in der Kopie ergänzt.
- Sonst stimmte sie mit dem Code überein.

## 2. Leistung

Gemessen mit Fenster, ohne VSync, acht Spieler, je 3 Sekunden. Startwert der Basis: höchstens 12 ms auf dem schwächsten
Zielrechner. Als Ersatz dafür dient die Grafik im Prozessor dieses PCs (AMD Radeon Graphics). **Annahme:** Sie ist eher
langsamer als ein Steam Deck; ein Steam Deck oder Büro-Laptop wurde nicht gemessen.

Zeit der Grafikkarte je Bild, kleinster und größter Wert aus bis zu drei Läufen:

| Szene | Radeon RX 7900 XT, 1920×1080 | Prozessorgrafik, 1920×1080 | Prozessorgrafik, 1280×720 |
| :--- | ---: | ---: | ---: |
| Plädoyer | 0,8 ms | **18,5 bis 23,6 ms** | 9,2 bis 9,3 ms |
| Urteil | 0,7 ms | **23,4 bis 24,7 ms** | 9,5 ms |
| Siegerehrung | 0,6 ms | **19,1 bis 25,3 ms** | 9,9 ms |

Bei 1280×720 hält das Spiel den Startwert ein, bei 1920×1080 nicht. Während der Messungen liefen auf dem PC auch andere
Godot-Programme, und die Figuren in der Schlange waren nicht immer dieselben. Kleine Unterschiede zählen darum nicht.

Was einzelne Effekte kosten (Plädoyer, Prozessorgrafik, 1920×1080, Schwankung 0,014 ms):

| Effekt | Kosten | Anteil |
| :--- | ---: | ---: |
| Glow | 3,9 ms | 20 % |
| Schatten | 2,9 ms | 15 % |
| Regenringe (nur mit Schalter) | 1,1 ms | 6 % |
| Nebel | 0,3 ms | 1 % |
| Oberfläche | 0,3 ms | 1 % |
| Tonwertkurve | 0,2 ms | 1 % |
| gemalte Pfützen | 0,2 ms | 1 % |

Gegen die Startwerte aus V5:

| Wert | Grenze | Gemessen | |
| :--- | ---: | ---: | :--- |
| Zeichenaufrufe mit Schatten | 500 | 2475 bis 3653 | deutlich darüber |
| Zeichenaufrufe ohne Schatten | 300 | 588 (Plädoyer) | darüber |
| Dreiecke | 750 000 | höchstens 50 049 | gut |
| Lichter mit Schatten | 2 | 2 | gut |

### Sparsame Grafik (nachgetragen)

Umschaltbar im Hauptmenü und in der Pause („Grafik: voll“ oder „Grafik: sparsam“), zum Messen mit `--grafik=sparsam`. Standard
bleibt voll. Sparsam zeichnet die 3D-Szene mit höchstens 720 statt 1080 Zeilen und lässt den Schatten der Straßenlaterne weg.
Oberfläche, Neonleuchten und der Schatten des Türstrahlers bleiben. Prozessorgrafik bei 1920×1080, acht Spieler, je ein Lauf:

| Szene | voll | sparsam | Zeichenaufrufe voll | sparsam |
| :--- | ---: | ---: | ---: | ---: |
| Plädoyer | 18,6 ms | 9,3 ms | 2947 | 750 |
| Urteil | 19,0 ms | 9,3 ms | 3655 | 898 |
| Siegerehrung | 19,2 ms | 9,6 ms | 2510 | 732 |

Nur mit der gröberen 3D-Szene waren es 11,0 bis 11,4 ms, also kaum Reserve.

![Oben voll, unten sparsam](bilder/2026-12-29-grafik-voll-sparsam.jpg)

**Vorschläge, nicht umgesetzt:** Kleine Teile (Mützenränder, Knöpfe, Deko)
keinen Schatten werfen lassen. Die Würfel einer Figur zu einem Netz zusammenfassen. Prozessorgrafik erkennen und die sparsame
Stufe dort beim ersten Start vorschlagen.

Nachmessen:

```bash
python tools/leistung.py --faelle plaedoyer,urteil,ehrung --sekunden 3 --schalter "--players=8 --seed=2"
python tools/leistung.py --faelle plaedoyer --effekte alle --schalter "--players=8 --seed=2 --regenringe" --godot-schalter "--gpu-index 1"
```

## 3. Regenringe

Eigene additive Fläche über den zwei gemalten Pfützen, in der Farbe des Neonschilds (`game/shaders/regenringe.gdshader`).
Die Leuchtflächen bleiben unverändert, der Teppich bleibt trocken. **Standardmäßig aus**, einschalten mit `--regenringe`.

Kosten: 0,04 ms auf der RX 7900 XT, 1,1 ms auf der Prozessorgrafik bei 1920×1080 und 0,5 ms bei 1280×720.

![Oben ohne, unten mit Regenringen, Oberfläche ausgeblendet](bilder/2026-12-29-regenringe-ohne-mit.jpg)

Im normalen Spielbild verdecken Karten und Aufgabenfeld den größten Teil der Straßenpfütze. Es regnet im Spiel sonst
nirgends. Die Ringe lohnen sich darum eher für Trailer und Menü. Sebastian entscheidet.

## 4. Bewegungsprüfung

Vorbild ist `tools/animcheck` aus [coop-anything](https://github.com/cranebeaker/coop-anything) (MIT, Commit `0d47b39`). Als Idee
taugt es, als Code nicht: Es rechnet mit Skelett-Animationen, hier bewegen Tweens starre Teile. Neu geschrieben in
`core/Diagnostics/MotionCheck.cs`, gemessen am laufenden Spiel mit `bash tools/spieltests.sh bewegung`.

Ergebnis für 16 Auftritte (8 Spieler, Startwert 3, eine Runde, rund 26 000 Messpunkte, zwei Läufe):

| Fehler | Befunde | |
| :--- | ---: | :--- |
| Rutschen | 12 bis 15 | beim Aufrücken in der Schlange, je 0,2 bis 0,5 s, Spitze 8 bis 45 m/s |
| Starre (entspricht der T-Pose) | 0 | |
| Schweben | 0 | erst ab 1 s, damit die Sprünge beim Jubeln nicht zählen |
| Einsinken | 0 | |
| Zittern | 0 | |

Die Figuren legen beim Aufrücken jede Strecke in derselben kurzen Zeit zurück, die Beine kommen dabei nicht mit.
Am stärksten ist es am Ende der Runde, wenn alle zugleich den Platz wechseln. **Vorschlag, nicht umgesetzt:** Dauer nach
Strecke wählen. Die Prüfung läuft im sechsfachen Zeitraffer; ob das Rutschen im Spiel stört, muss man ansehen.

## 5. Gefunden und danach behoben

**Abrechnung rutschte aus dem Bild.** Stimmte man in der Abrechnung schnell nacheinander ab, baute sich die Tafel neu auf und
stand danach samt Knopf „Weiter“ unterhalb des Bildes. Ursache: Umbrechende Texte haben direkt nach dem Neuaufbau noch keine
Breite und verlangen kurz 2500 bis 5800 px Höhe. Die Bühne (`_stageArea` in `MatchHud.cs`) wuchs mit und schrumpfte nicht
zurück, obwohl der Inhalt danach nur rund 400 bis 500 px brauchte. Jetzt setzt `FitStage` sie zurück. Der UI-Test schlägt fehl,
wenn ein Knopf der Bühne außerhalb des Bildes stehen bleibt; ohne die Behebung tat er das in allen drei Probeläufen.

## 6. Taugen die Tests?

Vorbild ist `tools/mutants` aus coop-anything (MIT, Commit `0d47b39`), neu geschrieben. 20 absichtliche Fehler im Kern und vier im
Spieltest, jeder auf einer Kopie des Repos. Hier wurde nichts davon eingecheckt.

| Regel | Eingebauter Fehler | Erkannt |
| :--- | :--- | :--- |
| Punkte | Peak zählt nicht doppelt; Punkte doppelt; Petzen schon ab der Hälfte; Gleichstand beim Geheimziel reicht | ja |
| Auftrag des Türstehers | gebrochener Bann egal; Pflicht trotz Bann-Vorrang; Hälfte zählt nicht | ja |
| Beschwerde und Tipps | halbe Beschwerde reicht; Beschwerde nie verbraucht; doppelter Tipp; Tipps unbegrenzt | ja |
| Verdeckte Informationen | Auftrag sichtbar; fremde Tipps sichtbar | ja |
| Netz | Gast friert ein; Bezug des Plädoyers egal; Erfahrung doppelt; Runde beliebig oft nachgeholt | ja |
| VIP | nur einer statt aller Punktgleichen | **erst mit neuem Test** |
| Rückkehr | Gebannter kommt zurück | **erst mit neuem Test** |
| Rückkehr | verbrauchter Joker kommt zurück | **erst mit neuem Test** |
