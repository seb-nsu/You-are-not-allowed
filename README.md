# You Are Not Allowed (Kommst hier nicht rein)

Online-Partyspiel für 3 bis 8 Spieler mit Sprachchat: Ein Spieler ist der Türsteher, alle anderen müssen ihn in einem kurzen Plädoyer überreden, sie in den Club zu lassen.

- **Konzept (Gesamtstand, offene Entscheidungen in Abschnitt 17):** [docs/konzept.md](docs/konzept.md)
- **Umsetzungsplan:** [docs/UMSETZUNGSPLAN.md](docs/UMSETZUNGSPLAN.md) (Phasen nach Abhängigkeiten, wer macht was, Werkzeuge)
- **Einrichtung (Godot, CI, Spiele-Basis, Cloud):** [docs/SETUP.md](docs/SETUP.md)
- **Projekt-Werkzeuge und Tests:** [docs/WERKZEUGE.md](docs/WERKZEUGE.md)
- **Herkunft der Assets:** [docs/ASSETS.md](docs/ASSETS.md)

## Stand (7. Dezember 2026)

Phase 0 (Einrichtung): Projektgerüst nach `projekte/_vorlage-dotnet` der Spiele-Basis und dem Aufbau von Two behind the wheel. Godot 4.7.2 .NET mit C#, Jolt, PS1-Shader, Steamworks.NET; enginefreier Kern in `core/` mit xUnit-Tests; CI mit Tests, Smoke-Test und Export. Noch kein Gameplay.

## Starten und testen

Godot 4.7.2 .NET öffnen, `game/project.godot` laden, einmal **Build**, dann **F5**.

```bash
bash tools/test.sh            # Kern-Tests und Godot-Tests (Windows: tools\test.ps1)
bash tools/spieltests.sh      # Headless-Spieltests, z. B. Smoke-Test (Windows: tools\spieltests.ps1)
```
