# You Are Not Allowed (Kommst hier nicht rein)

Online-Partyspiel für 3 bis 8 Spieler mit Sprachchat: Ein Spieler ist der Türsteher, alle anderen müssen ihn in einem kurzen Plädoyer überreden, sie in den Club zu lassen.

- **Konzept (Gesamtstand, Entscheidungen E-01 bis E-16 in Abschnitt 17):** [docs/konzept.md](docs/konzept.md)
- **Umsetzungsplan:** [docs/UMSETZUNGSPLAN.md](docs/UMSETZUNGSPLAN.md) (Phasen nach Abhängigkeiten, wer macht was, Werkzeuge)
- **Einrichtung (Godot, CI, Spiele-Basis, Cloud):** [docs/SETUP.md](docs/SETUP.md)
- **Projekt-Werkzeuge und Tests:** [docs/WERKZEUGE.md](docs/WERKZEUGE.md)
- **Prototyp (was gebaut ist, Startschalter, Arbeitsannahmen):** [docs/PROTOTYP.md](docs/PROTOTYP.md)
- **Art-Bible und Palette:** [docs/ART-BIBLE.md](docs/ART-BIBLE.md)
- **Karten (Format, Schreibregeln, Ideen der Testgruppe):** [docs/cards/](docs/cards/)
- **2-Spieler-Duell „Stammgast-Prüfung“ (Update, spezifiziert):** [docs/duel/](docs/duel/SPEZIFIKATION.md)
- **Playtests mit fremden Gruppen:** [docs/playtests/](docs/playtests/)
- **Herkunft der Assets:** [docs/ASSETS.md](docs/ASSETS.md)
- **KI-Offenlegung (Entwurf):** [docs/KI-OFFENLEGUNG.md](docs/KI-OFFENLEGUNG.md)

## Stand (29. Dezember 2026)

**Phase 0 (Einrichtung)** steht: Gerüst nach `projekte/_vorlage-dotnet` der Spiele-Basis, Godot 4.7.2 .NET mit C#, Jolt, PS1-Shader und Steamworks.NET, enginefreier Kern in `core/` mit xUnit-Tests, CI mit Tests, Smoke-Test und Export.

**Phase 1 (digitaler Prototyp)** ist im Code umgesetzt: Eine Partie läuft mit Runden-State-Machine, Karten, Wetten, Urteil und Punkten gegen Bots mit Oberfläche, über ENet und über Steam (Lobby bis 8, Einladen über das Overlay, Voice mit Lip-Sync, Noise-Gate, wahlweise Push-to-Talk). Offen ist der Test mit einem zweiten Steam-Konto (1.8): Client-Weg und Stimme über das Netz sind mit Menschen noch nicht geprüft.

**Vorgezogen aus Phase 3 und 5:** Reconnect und Host-Migration, Lobby-Schutz (Stumm, Melden, Rauswerfen, Schreischutz), Clubstraße mit Licht und Neonschild für alle 8 Clubs, Club-Musik als ACE-Step-Loops, Figuren, Körper und Props aus Blockbench in der bestätigten Palette, Zoo und Geheimbund-Keller, Deck-Editor, Streamer-Modus mit Twitch-Abstimmung (echte Verbindung ungetestet), öffentliche Lobbys, Karrierelevel und Ergebniskarte.

**Seit dem 9. Dezember dazugekommen:** neue Oberfläche, Figuren und Clubs, eine sparsame Grafikstufe für schwache Grafikkarten, Tests mit schlechter Leitung und das [Papierspiel](docs/cards/PAPIERSPIEL.md) zum Ausdrucken.

**Karten:** voller Umfang als Entwurf (331 Rollen, 200 Ausreden, 80 Geheimziele, 60 Türsteher-Aufträge, 20 Joker); die finalen Texte schreibt Sebastian.

Was je Aufgabe gebaut ist und welche Arbeitsannahmen gelten, steht in [docs/PROTOTYP.md](docs/PROTOTYP.md); der Stand je Phase im [Umsetzungsplan](docs/UMSETZUNGSPLAN.md).

## Starten und testen

Godot 4.7.2 .NET öffnen, `game/project.godot` laden, einmal **Build**, dann **F5**.

```bash
bash tools/test.sh            # Kern-Tests und Godot-Tests (Windows: tools\test.ps1)
bash tools/spieltests.sh      # Headless-Spieltests, z. B. Smoke-Test (Windows: tools\spieltests.ps1)
```

## Lizenz

Alle Rechte vorbehalten, siehe [LICENSE](LICENSE). Fremde Teile behalten ihre eigene Lizenz ([docs/ASSETS.md](docs/ASSETS.md)).
