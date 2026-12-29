using System;
using System.Linq;
using KommstHierNichtRein.Core.Diagnostics;
using Xunit;

namespace KommstHierNichtRein.Core.Tests;

/// <summary>Jede Prüfung bekommt eine Figur mit genau ihrem Fehler und muss nur den melden; die gesunde Figur meldet nichts.</summary>
public class MotionCheckTests
{
    /// <summary>Zwei Sekunden Gehen mit 2 m/s, Beine im Takt des Spiels (11 rad/s, 34 Grad).</summary>
    private static MotionSample[] Walk(Func<MotionSample, int, MotionSample>? change = null) =>
        Enumerable.Range(0, 60).Select(i =>
        {
            double t = i / 30.0, leg = 34 * Math.Sin(t * 11);
            var s = new MotionSample(t, 2 * t, 0, 0.01, 90, leg, leg);
            return change is null ? s : change(s, i);
        }).ToArray();

    private static void Only(MotionFault fault, MotionSample[] samples)
    {
        var found = MotionCheck.Check("Gast", samples);
        Assert.Equal(fault, Assert.Single(found.Select(f => f.Fault).Distinct()));
        Assert.StartsWith("Gast: " + fault, found[0].ToString());
    }

    [Fact]
    public void GesundeFigur_MeldetNichts() => Assert.Empty(MotionCheck.Check("Gast", Walk()));

    [Fact]
    public void Leer_MeldetNichts() => Assert.Empty(MotionCheck.Check("Gast", Array.Empty<MotionSample>()));

    [Fact]
    public void Rutschen_OhneBeinbewegung() => Only(MotionFault.Sliding, Walk((s, i) => s with { LegAngle = 1 }));

    [Fact]
    public void Rutschen_ZuSchnellFuerDieSchritte() => Only(MotionFault.Sliding, Walk((s, i) => s with { X = 9 * s.Time }));

    [Fact]
    public void KoerperOhneBeine_RutschtNicht() => Assert.Empty(MotionCheck.Check("Pizza", Walk((s, i) => s with { LegAngle = null })));

    [Fact]
    public void Starre_WennSichNichtsBewegt() => Only(MotionFault.Frozen, Walk((s, i) => s with { X = 0, LegAngle = 0, Pose = 5 }));

    [Fact]
    public void Schweben_ErstNachMindestdauer()
    {
        Only(MotionFault.Floating, Walk((s, i) => s with { FootHeight = 0.2 }));
        // Ein Hüpfer beim Jubeln ist kein Schweben.
        Assert.Empty(MotionCheck.Check("Gast", Walk((s, i) => s with { FootHeight = i % 12 < 9 ? 0.2 : 0 })));
    }

    [Fact]
    public void Einsinken() => Only(MotionFault.Sinking, Walk((s, i) => s with { FootHeight = -0.1 }));

    [Fact]
    public void Zittern_ImOrtUndInDerBlickrichtung()
    {
        Only(MotionFault.Jitter, Walk((s, i) => s with { X = i % 2 * 0.03, LegAngle = 20 }));
        Only(MotionFault.Jitter, Walk((s, i) => s with { Heading = i % 2 == 0 ? 175 : -175 }));
        // Eine Drehung über den Sprung von 180 auf -180 Grad ist kein Zittern.
        Assert.Empty(MotionCheck.Check("Gast", Walk((s, i) => s with { Heading = i * 12 % 360 - 180 })));
    }
}
