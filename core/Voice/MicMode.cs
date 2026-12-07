using System;

namespace KommstHierNichtRein.Core.Voice;

/// <summary>Wie das eigene Mikro sendet (Entscheidung Sebastians, 07.12.2026: offen als Standard, Push-to-Talk wählbar).</summary>
public enum MicMode
{
    /// <summary>Mikro dauerhaft offen; das Noise-Gate hält Tippen und Rauschen zurück.</summary>
    Open,
    /// <summary>Nur bei gehaltener Taste; dann ohne Noise-Gate, damit der Wortanfang nicht im Anlauf hängen bleibt.</summary>
    PushToTalk,
}

/// <summary>Regeln für <see cref="MicMode"/>, enginefrei und testbar.</summary>
public static class MicControl
{
    /// <summary>Ob Steam gerade aufnehmen soll.</summary>
    /// <param name="mode">Gewählter Modus.</param>
    /// <param name="micOn">Mikro überhaupt an (z. B. nicht stummgeschaltet).</param>
    /// <param name="keyHeld">Push-to-Talk-Taste gedrückt.</param>
    public static bool Transmit(MicMode mode, bool micOn, bool keyHeld) =>
        micOn && (mode == MicMode.Open || keyHeld);

    /// <summary>Push-to-Talk entscheidet der Spieler selbst; das Gate würde dann nur den Wortanfang kosten.</summary>
    public static bool UseGate(MicMode mode) => mode == MicMode.Open;

    /// <summary>Wert aus der Einstellungsdatei; Unbekanntes fällt auf <see cref="MicMode.Open"/> zurück.</summary>
    public static MicMode Parse(string? value) =>
        string.Equals(value?.Trim(), "push_to_talk", StringComparison.OrdinalIgnoreCase) ? MicMode.PushToTalk : MicMode.Open;

    /// <summary>Wert für die Einstellungsdatei.</summary>
    public static string Format(MicMode mode) => mode == MicMode.PushToTalk ? "push_to_talk" : "open";
}
