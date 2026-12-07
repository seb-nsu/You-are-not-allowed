namespace KommstHierNichtRein.Core.Voice;

/// <summary>Was ein Schritt von <see cref="SpeechBursts"/> erkannt hat.</summary>
[System.Flags]
public enum BurstEvent
{
    None = 0,
    /// <summary>Ein neuer Sprechstoß hat begonnen (zählt als Wort).</summary>
    Word = 1,
    /// <summary>Nach dem Sprechen ist lange genug Ruhe: Ende einer Sprechphase (Squelch der Raumstation).</summary>
    TalkEnded = 2,
}

/// <summary>
/// Grobe Wort- und Sprechphasen-Erkennung aus dem Lip-Sync-Pegel, ohne Spracherkennung (Konzept 8: keine
/// Spracherkennung, Regelbrüche melden die Spieler). Ein Wort ist ein Pegelstoß über <see cref="OnLevel"/>, der
/// mindestens <see cref="MinWordMs"/> dauert und dem mindestens <see cref="MinGapMs"/> Pause vorausging. Das zählt
/// eher Silbengruppen als Wörter und ist für den Wortzähler im Techno-Bunker als Anhaltspunkt gedacht; die Gäste
/// melden Verstöße weiter selbst. Nach <see cref="EndMs"/> Ruhe gilt eine Sprechphase als beendet.
/// </summary>
public sealed class SpeechBursts
{
    public const float DefaultOnLevel = 0.25f;
    public const float DefaultOffLevel = 0.12f;
    public const double DefaultMinWordMs = 60;
    public const double DefaultMinGapMs = 140;
    public const double DefaultEndMs = 400;

    private bool _loud;
    private bool _countable;
    private bool _counted;
    private double _loudMs;
    private double _quietMs = double.PositiveInfinity;
    private double _quietBefore;
    private bool _talking;

    public float OnLevel { get; set; } = DefaultOnLevel;
    public float OffLevel { get; set; } = DefaultOffLevel;
    public double MinWordMs { get; set; } = DefaultMinWordMs;
    public double MinGapMs { get; set; } = DefaultMinGapMs;
    public double EndMs { get; set; } = DefaultEndMs;

    /// <summary>Gezählte Wörter seit dem letzten <see cref="Reset"/>.</summary>
    public int Words { get; private set; }

    /// <summary>Gerade in einer Sprechphase (seit dem ersten Wort nicht <see cref="EndMs"/> still).</summary>
    public bool Talking => _talking;

    /// <summary>Zähler auf null, z. B. wenn der nächste Gast vortritt. Eine laufende Sprechphase bleibt erhalten.</summary>
    public void Reset() => Words = 0;

    /// <summary>Einen Pegelwert (0 bis 1) für <paramref name="ms"/> Millisekunden verarbeiten.</summary>
    public BurstEvent Push(float level, double ms)
    {
        var result = BurstEvent.None;
        bool loud = _loud ? level > OffLevel : level >= OnLevel;
        if (loud)
        {
            if (!_loud)
            {
                _quietBefore = _quietMs;
                _countable = _quietMs >= MinGapMs;
                _loudMs = 0;
                _counted = false;
            }
            _loudMs += ms;
            if (!_counted && _loudMs >= MinWordMs)
            {
                _counted = true;
                _talking = true;
                if (_countable)
                {
                    Words++;
                    result |= BurstEvent.Word;
                }
            }
        }
        else
        {
            // Ende eines Stoßes: echte Sprache setzt die Pause zurück, ein kurzes Knacken (Taste) zählt als Pause mit.
            if (_loud) _quietMs = _counted ? 0 : _quietBefore + _loudMs;
            _quietMs += ms;
            if (_talking && _quietMs >= EndMs)
            {
                _talking = false;
                result |= BurstEvent.TalkEnded;
            }
        }
        _loud = loud;
        return result;
    }
}
