# E-13: Welche Steamworks-Anbindung? (Bericht zu Aufgabe 1.7, Stand 7. Dezember 2026)

**Empfehlung:** Für den Prototyp bei **Steamworks.NET 2024.8.0** bleiben, wie in Two behind the wheel. Vor dem Vertical Slice (Phase 3) auf **Steamworks.NET.AnyCPU** wechseln, gemeinsam mit Two.

## Was es gibt

| Paket | Stand | SDK | Hinweise |
| :--- | :--- | :--- | :--- |
| Steamworks.NET 2024.8.0 (NuGet, heute im Projekt) | 29.08.2024 | 1.60 | netstandard2.1, eine Assembly je Plattform; die nativen Bibliotheken holt unser Build aus dem Standalone-Zip von GitHub (mit Prüfsumme). Auf NuGet seit 2024 nicht mehr aktualisiert |
| Steamworks.NET von rlabrecque (GitHub-Releases) | 2025.163.0, Dezember 2025 | 1.63 | Standalone-Zip nur über GitHub, nicht als NuGet-Paket |
| Steamworks.NET.AnyCPU (NuGet, Fork von Akarinnnnn) | 2026.165.3, 22.10.2026 | 1.65 | eine Assembly für alle Plattformen, nur .NET 8 und neuer (passt zu Godot 4.7 .NET), MIT-Lizenz, gepflegt |

## Was wir heute brauchen und SDK 1.60 schon kann

- Lobby, Einladungen über das Overlay, Rich Presence
- Steam Networking Messages mit Valve-Relay (Spiel und Stimme auf getrennten Kanälen)
- Voice: `StartVoiceRecording`, `GetVoice`, `DecompressVoice`
- Steam-Timeline: Markierungen, Spielmodus, Zustandszeile (1.17)

Alles davon läuft im Prototyp und ist auf Sebastians PC mit App 480 geprüft (Lobby, Partie als Host, Voice-Echo). Für den Prototyp gibt es also keinen Grund zu wechseln.

## Warum später trotzdem wechseln

- Steamworks.NET auf NuGet ist seit 2024 eingefroren. Neue SDK-Funktionen und Fehlerbehebungen kommen nur noch über GitHub oder den AnyCPU-Fork.
- Valve hat die Timeline-Schnittstelle nach SDK 1.60 überarbeitet. Beim Wechsel muss `game/src/Clips/SteamTimelineRecorder.cs` angepasst werden; die Logik in `core/Clips/` bleibt.
- AnyCPU braucht nur noch eine Assembly statt einer pro Plattform. Das vereinfacht den Export und die CI.
- Two nutzt dasselbe Paket. Ein gemeinsamer Wechsel spart doppelte Arbeit und hält die Spiele-Basis einheitlich.

## Risiken des Wechsels

- Der AnyCPU-Fork hängt an einer Person. Fällt die Pflege weg, ist der Weg zurück zu rlabrecques Standalone-Zip offen, weil die API dieselbe ist.
- Die nativen Bibliotheken (steam_api64.dll, libsteam_api.so) müssen weiter aus dem Steamworks SDK kommen. Unser Build-Schritt mit Prüfsumme bleibt dafür nötig.

## Entscheidung

Sebastian hat am 7. Dezember 2026 entschieden: **sofort auf Steamworks.NET.AnyCPU wechseln.** Umgesetzt mit 2026.165.2, weil 2026.165.3 nur für .NET 10 gebaut ist. Dabei aufgefallen: `SteamNativeLibraryNameHelper.ResolvePlatformBinaryFileName` lässt unter Linux das Präfix im Dateinamen stehen; `game/src/Net/SteamNative.cs` bildet den Namen deshalb selbst. Two bleibt vorerst beim alten Paket.

Quellen: [Steamworks.NET auf NuGet](https://www.nuget.org/packages/Steamworks.NET), [Steamworks.NET.AnyCPU auf NuGet](https://www.nuget.org/packages/Steamworks.NET.AnyCPU/), [Releases von rlabrecque/Steamworks.NET](https://github.com/rlabrecque/Steamworks.NET/releases).
