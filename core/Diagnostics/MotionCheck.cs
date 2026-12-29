using System;
using System.Collections.Generic;
using System.Globalization;

namespace KommstHierNichtRein.Core.Diagnostics;

public enum MotionFault
{
    /// <summary>Kommt voran, ohne die Beine zu bewegen, oder schneller, als die Schritte hergeben.</summary>
    Sliding,
    /// <summary>Kein Teil bewegt sich: die Entsprechung zur T-Pose bei Figuren ohne Skelett.</summary>
    Frozen,
    Floating,
    Sinking,
    /// <summary>Position oder Blickrichtung springt schnell hin und her.</summary>
    Jitter,
}

/// <param name="X">Ort auf dem Boden in Metern.</param>
/// <param name="FootHeight">Tiefster Punkt der Figur über dem Boden in Metern.</param>
/// <param name="Heading">Blickrichtung in Grad.</param>
/// <param name="LegAngle">Beinausschlag in Grad; null bei Körpern ohne Beine.</param>
/// <param name="Pose">Summe aller Gliedmaßenwinkel; ändert sie sich nicht, steht die Figur starr.</param>
public readonly record struct MotionSample(double Time, double X, double Z, double FootHeight, double Heading, double? LegAngle, double Pose);

public sealed record MotionFinding(string Figure, MotionFault Fault, double From, double To, double Worst)
{
    public override string ToString() => string.Format(CultureInfo.InvariantCulture, "{0}: {1} von {2:0.00} bis {3:0.00} s, Spitze {4:0.00}", Figure, Fault, From, To, Worst);
}

/// <summary>
/// Sucht in den Bewegungsdaten einer Figur nach den üblichen Darstellungsfehlern. Reine Rechnung, damit xUnit sie prüfen
/// kann; die Daten sammelt der Spieltest <c>bewegung</c>. Aufbau nach coop-anything, <c>tools/animcheck</c> (MIT, Commit
/// 0d47b39), neu geschrieben: Ein Befund zählt erst, wenn er eine Mindestdauer durchhält.
/// </summary>
public static class MotionCheck
{
    /// <summary>Ab hier gilt eine Figur als unterwegs (m/s).</summary>
    public const double MovingSpeed = 0.5;
    /// <summary>Unter diesem Ausschlag stehen die Beine (Grad, größter Wert der letzten <see cref="StrideWindow"/>).</summary>
    public const double LegsStill = 6;
    public const double StrideWindow = 0.35;
    /// <summary>Schneller geben es die Schritte nicht her: Schrittweite rund 0,9 m bei 3,5 Schritten je Sekunde, doppelt gerechnet.</summary>
    public const double MaxWalkSpeed = 6.3;
    public const double SlidingSeconds = 0.15;
    public const double FrozenSeconds = 1.0;
    public const double HeightTolerance = 0.06;
    /// <summary>Länger als zwei Sprünge beim Jubeln (je 0,45 s, der kurze Bodenkontakt fällt zwischen zwei Messpunkte).</summary>
    public const double FloatingSeconds = 1.0;
    public const double SinkingSeconds = 0.5;
    public const double JitterWindow = 0.5;
    public const int JitterReversals = 5;
    public const double JitterStep = 0.02;
    public const double JitterDegrees = 8;

    public static IReadOnlyList<MotionFinding> Check(string figure, IReadOnlyList<MotionSample> s)
    {
        var found = new List<MotionFinding>();
        Streak(MotionFault.Sliding, SlidingSeconds, i =>
        {
            double speed = Speed(s, i);
            if (speed <= MovingSpeed || s[i].LegAngle is null) return 0;
            return speed > MaxWalkSpeed || Stride(s, i) < LegsStill ? speed : 0;
        });
        Streak(MotionFault.Frozen, FrozenSeconds, i => i > 0 && Math.Abs(s[i].Pose - s[i - 1].Pose) < 1e-4 ? 1 : 0);
        Streak(MotionFault.Floating, FloatingSeconds, i => s[i].FootHeight > HeightTolerance ? s[i].FootHeight : 0);
        Streak(MotionFault.Sinking, SinkingSeconds, i => s[i].FootHeight < -HeightTolerance ? -s[i].FootHeight : 0);
        Streak(MotionFault.Jitter, 0, i => Reversals(s, i) is var n and >= JitterReversals ? n : 0);
        return found;

        void Streak(MotionFault fault, double seconds, Func<int, double> bad)
        {
            int start = -1;
            double worst = 0;
            for (int i = 0; i <= s.Count; i++)
            {
                double value = i < s.Count ? bad(i) : 0;
                if (value > 0)
                {
                    if (start < 0) (start, worst) = (i, 0);
                    worst = Math.Max(worst, value);
                }
                else if (start >= 0)
                {
                    if (s[i - 1].Time - s[start].Time >= seconds) found.Add(new MotionFinding(figure, fault, s[start].Time, s[i - 1].Time, worst));
                    start = -1;
                }
            }
        }
    }

    private static double Speed(IReadOnlyList<MotionSample> s, int i)
    {
        if (i == 0 || s[i].Time <= s[i - 1].Time) return 0;
        return Math.Sqrt(Math.Pow(s[i].X - s[i - 1].X, 2) + Math.Pow(s[i].Z - s[i - 1].Z, 2)) / (s[i].Time - s[i - 1].Time);
    }

    private static double Stride(IReadOnlyList<MotionSample> s, int i)
    {
        double max = 0;
        // Auch ein Stück voraus schauen: Beim Anlaufen brauchen die Beine einen Moment.
        for (int k = i; k >= 0 && s[i].Time - s[k].Time <= StrideWindow / 2; k--) max = Math.Max(max, Math.Abs(s[k].LegAngle ?? 0));
        for (int k = i; k < s.Count && s[k].Time - s[i].Time <= StrideWindow / 2; k++) max = Math.Max(max, Math.Abs(s[k].LegAngle ?? 0));
        return max;
    }

    /// <summary>Größte Zahl der Richtungswechsel im Zeitfenster vor <paramref name="i"/>, einzeln für x, z und Blickrichtung.</summary>
    private static int Reversals(IReadOnlyList<MotionSample> s, int i)
    {
        int Count(Func<MotionSample, double> value, double step, bool angle)
        {
            int n = 0, sign = 0;
            for (int k = i; k > 0 && s[i].Time - s[k - 1].Time <= JitterWindow; k--)
            {
                double d = value(s[k]) - value(s[k - 1]);
                if (angle) d = Math.IEEERemainder(d, 360);
                if (Math.Abs(d) < step) continue;
                if (sign != 0 && Math.Sign(d) != sign) n++;
                sign = Math.Sign(d);
            }
            return n;
        }
        return Math.Max(Count(x => x.Heading, JitterDegrees, true), Math.Max(Count(x => x.X, JitterStep, false), Count(x => x.Z, JitterStep, false)));
    }
}
