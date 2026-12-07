using System;

namespace KommstHierNichtRein.Core.Voice;

/// <summary>
/// Schreischutz (Konzept 9, Umsetzungsplan 3.8): Jeder Empfänger beobachtet die Stimmen, die bei ihm ankommen. Ist ein
/// Sprecher über ein paar Sekunden Sprechzeit überwiegend übersteuert, wird er auf 25 % gedrosselt (−12 dB) und gilt
/// als „heiser“. Die Drossel bleibt mindestens <see cref="HoarseSeconds"/> und endet erst, wenn er wieder normal spricht.
/// Läuft lokal, ohne Server und ohne Abstimmung zwischen den Rechnern.
/// </summary>
public sealed class ScreamGuard
{
    /// <summary>Ab diesem Pegel (dBFS nach der Anhebung) zählt ein Stück als übersteuert.</summary>
    public const float LoudDb = -6f;
    /// <summary>Darunter ist Stille und zählt nicht als Sprechzeit.</summary>
    public const float SpeechDb = -45f;
    /// <summary>Zeitkonstante des gleitenden Fensters.</summary>
    public const double WindowSeconds = 3.0;
    /// <summary>So viel Sprechzeit muss im Fenster liegen, bevor geurteilt wird.</summary>
    public const double MinSpeechSeconds = 1.5;
    /// <summary>Anteil übersteuerter Sprechzeit, ab dem gedrosselt wird.</summary>
    public const double TripShare = 0.6;
    /// <summary>Unter diesem Anteil darf die Drossel wieder weg.</summary>
    public const double ReleaseShare = 0.25;
    public const double HoarseSeconds = 15.0;
    /// <summary>25 % Amplitude.</summary>
    public const float ThrottleDb = -12f;

    private double _loud;
    private double _speech;
    private double _hoarseLeft;

    public bool Hoarse { get; private set; }
    /// <summary>Zusätzliche Dämpfung für die Wiedergabe dieses Sprechers.</summary>
    public float GainDb => Hoarse ? ThrottleDb : 0f;
    /// <summary>Anteil übersteuerter Sprechzeit im Fenster (0 bis 1).</summary>
    public double LoudShare => _speech <= 0 ? 0 : _loud / _speech;

    /// <summary>Ein Stück Sprache mit Pegel <paramref name="levelDb"/> und Dauer <paramref name="seconds"/>.</summary>
    public void Feed(float levelDb, double seconds)
    {
        if (seconds <= 0) return;
        double decay = Math.Exp(-seconds / WindowSeconds);
        _loud *= decay;
        _speech *= decay;
        if (levelDb > SpeechDb) _speech += seconds;
        if (levelDb >= LoudDb) _loud += seconds;
        Update(seconds);
    }

    /// <summary>Zeit ohne Sprache (z. B. pro Frame, wenn nichts ankommt).</summary>
    public void Idle(double seconds)
    {
        if (seconds <= 0) return;
        double decay = Math.Exp(-seconds / WindowSeconds);
        _loud *= decay;
        _speech *= decay;
        Update(seconds);
    }

    private void Update(double seconds)
    {
        if (Hoarse)
        {
            _hoarseLeft = Math.Max(0, _hoarseLeft - seconds);
            if (_hoarseLeft <= 0 && LoudShare < ReleaseShare) Hoarse = false;
            return;
        }
        if (_speech >= MinSpeechSeconds && LoudShare >= TripShare)
        {
            Hoarse = true;
            _hoarseLeft = HoarseSeconds;
        }
    }
}
