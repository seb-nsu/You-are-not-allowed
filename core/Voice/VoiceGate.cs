using System;
using System.Collections.Generic;

namespace KommstHierNichtRein.Core.Voice;

/// <summary>
/// Noise-Gate auf der Sendeseite (nach dem Echo-Test vom 07.12.: mit +12 dB kommen Tastaturgeräusche mit).
/// Ein Paket geht nur durch, wenn sein Pegel über <see cref="ThresholdDb"/> liegt. Zum Öffnen muss der Pegel mindestens
/// <see cref="OpenMs"/> am Stück darüber bleiben: ein Tastenanschlag ist kürzer, eine Silbe länger. Die Pakete dieser
/// Anlaufzeit werden gehalten und beim Öffnen mitgeschickt, damit der Wortanfang nicht fehlt. Nach dem letzten lauten
/// Paket bleibt das Gate <see cref="HoldMs"/> offen, damit leise Wortenden und kurze Pausen nicht abreißen.
/// </summary>
/// <typeparam name="T">Pakettyp (im Spiel die komprimierten Steam-Pakete).</typeparam>
public sealed class VoiceGate<T>
{
    /// <summary>Schwelle in dBFS, gemessen nach der Anhebung (<c>VoiceChat.GainDb</c>), siehe PROTOTYP.md.</summary>
    public const float DefaultThresholdDb = -36f;
    public const double DefaultOpenMs = 60;
    public const double DefaultHoldMs = 200;

    private static readonly IReadOnlyList<T> None = Array.Empty<T>();
    private readonly List<T> _pending = new();
    private double _aboveMs;
    private float _pendingMaxDb = float.NegativeInfinity;
    private double _holdLeftMs;

    public VoiceGate(float thresholdDb = DefaultThresholdDb, double openMs = DefaultOpenMs, double holdMs = DefaultHoldMs)
    {
        ThresholdDb = thresholdDb;
        OpenMs = openMs;
        HoldMs = holdMs;
    }

    public float ThresholdDb { get; set; }
    public double OpenMs { get; set; }
    public double HoldMs { get; set; }
    public bool IsOpen { get; private set; }

    /// <summary>Durchgelassene Pakete insgesamt.</summary>
    public long Passed { get; private set; }
    /// <summary>Verworfene Pakete insgesamt.</summary>
    public long Blocked { get; private set; }
    /// <summary>Lautestes verworfenes Paket seit <see cref="ResetPeaks"/> (für das Echo-Test-Log).</summary>
    public float MaxBlockedDb { get; private set; } = float.NegativeInfinity;
    /// <summary>Lautestes Paket überhaupt seit <see cref="ResetPeaks"/>.</summary>
    public float MaxInputDb { get; private set; } = float.NegativeInfinity;

    public void ResetPeaks()
    {
        MaxBlockedDb = float.NegativeInfinity;
        MaxInputDb = float.NegativeInfinity;
    }

    /// <summary>Ein Paket mit seinem Pegel (dBFS) und seiner Dauer. Gibt zurück, was jetzt gesendet werden soll (oft nichts).</summary>
    public IReadOnlyList<T> Push(T packet, float levelDb, double durationMs)
    {
        MaxInputDb = Math.Max(MaxInputDb, levelDb);
        bool above = levelDb >= ThresholdDb;
        if (IsOpen)
        {
            if (above) _holdLeftMs = HoldMs;
            if (above || _holdLeftMs > 0)
            {
                if (!above) _holdLeftMs -= durationMs;
                Passed++;
                return new[] { packet };
            }
            IsOpen = false;
        }

        if (!above)
        {
            Drop(levelDb, 1);
            return None;
        }

        _pending.Add(packet);
        _pendingMaxDb = Math.Max(_pendingMaxDb, levelDb);
        _aboveMs += durationMs;
        if (_aboveMs < OpenMs) return None;

        IsOpen = true;
        _holdLeftMs = HoldMs;
        var release = _pending.ToArray();
        Passed += release.Length;
        ResetPending();
        return release;
    }

    private void Drop(float levelDb, int count)
    {
        Blocked += _pending.Count + count;
        MaxBlockedDb = Math.Max(MaxBlockedDb, Math.Max(levelDb, _pendingMaxDb));
        ResetPending();
    }

    private void ResetPending()
    {
        _pending.Clear();
        _aboveMs = 0;
        _pendingMaxDb = float.NegativeInfinity;
    }

    /// <summary>RMS-Pegel in dBFS eines 16-Bit-PCM-Puffers (little endian), nach Anhebung um <paramref name="gainDb"/>.</summary>
    public static float LevelDb(ReadOnlySpan<byte> pcm16, float gainDb = 0f)
    {
        int samples = pcm16.Length / 2;
        if (samples == 0) return float.NegativeInfinity;
        double sum = 0;
        for (int i = 0; i < samples; i++)
        {
            double v = (short)(pcm16[2 * i] | (pcm16[2 * i + 1] << 8)) / 32768.0;
            sum += v * v;
        }
        if (sum <= 0) return float.NegativeInfinity;
        return (float)(10.0 * Math.Log10(sum / samples)) + gainDb;
    }
}
