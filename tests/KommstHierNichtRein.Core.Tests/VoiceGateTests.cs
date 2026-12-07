using System;
using System.Linq;
using KommstHierNichtRein.Core.Voice;
using Xunit;

namespace KommstHierNichtRein.Core.Tests;

public class VoiceGateTests
{
    private const double Packet = 20;
    private static VoiceGate<int> Gate() => new(thresholdDb: -36f, openMs: 60, holdMs: 200);

    [Fact]
    public void Push_Stille_BleibtZu()
    {
        var gate = Gate();
        for (int i = 0; i < 100; i++) Assert.Empty(gate.Push(i, -60f, Packet));
        Assert.False(gate.IsOpen);
        Assert.Equal(100, gate.Blocked);
        Assert.Equal(0, gate.Passed);
        Assert.Equal(-60f, gate.MaxBlockedDb);
    }

    [Fact]
    public void Push_TastenanschlagKuerzerAlsAnlaufzeit_BleibtStumm()
    {
        var gate = Gate();
        int n = 0;
        // Schnelles Tippen: je ein lautes Paket (20 ms Klick), dann Ruhe.
        for (int key = 0; key < 30; key++)
        {
            Assert.Empty(gate.Push(n++, -20f, Packet));
            Assert.Empty(gate.Push(n++, -55f, Packet));
            Assert.Empty(gate.Push(n++, -55f, Packet));
        }
        Assert.False(gate.IsOpen);
        Assert.Equal(0, gate.Passed);
        Assert.Equal(90, gate.Blocked);
        Assert.Equal(-20f, gate.MaxBlockedDb);
    }

    [Fact]
    public void Push_Sprache_OeffnetUndSchicktDenAnfangMit()
    {
        var gate = Gate();
        Assert.Empty(gate.Push(1, -30f, Packet));
        Assert.Empty(gate.Push(2, -30f, Packet));
        Assert.Equal(new[] { 1, 2, 3 }, gate.Push(3, -30f, Packet));
        Assert.True(gate.IsOpen);
        Assert.Equal(new[] { 4 }, gate.Push(4, -28f, Packet));
        Assert.Equal(4, gate.Passed);
    }

    [Fact]
    public void Push_Haltezeit_LaesstLeiseWortendenDurchUndSchliesstDann()
    {
        var gate = Gate();
        for (int i = 0; i < 3; i++) gate.Push(i, -30f, Packet);
        Assert.True(gate.IsOpen);
        // 200 ms Haltezeit = 10 leise Pakete zu 20 ms gehen noch durch.
        var leise = Enumerable.Range(10, 10).Select(i => gate.Push(i, -60f, Packet).Count).ToArray();
        Assert.All(leise, c => Assert.Equal(1, c));
        Assert.Empty(gate.Push(99, -60f, Packet));
        Assert.False(gate.IsOpen);
        Assert.Equal(13, gate.Passed);
        Assert.Equal(1, gate.Blocked);
    }

    [Fact]
    public void Push_LautesPaketInHaltezeit_VerlaengertSie()
    {
        var gate = Gate();
        for (int i = 0; i < 3; i++) gate.Push(i, -30f, Packet);
        for (int i = 0; i < 8; i++) Assert.Single(gate.Push(i, -60f, Packet));
        Assert.Single(gate.Push(50, -30f, Packet));
        for (int i = 0; i < 10; i++) Assert.Single(gate.Push(i, -60f, Packet));
        Assert.Empty(gate.Push(0, -60f, Packet));
        Assert.False(gate.IsOpen);
    }

    [Fact]
    public void Push_AbgebrochenerAnlauf_VerwirftGehalteneUndZaehltSie()
    {
        var gate = Gate();
        gate.Push(1, -25f, Packet);
        gate.Push(2, -30f, Packet);
        Assert.Empty(gate.Push(3, -50f, Packet));
        Assert.Equal(3, gate.Blocked);
        Assert.Equal(-25f, gate.MaxBlockedDb);
        // Nach dem Abbruch beginnt die Anlaufzeit neu.
        Assert.Empty(gate.Push(4, -30f, Packet));
        Assert.Empty(gate.Push(5, -30f, Packet));
        Assert.Equal(3, gate.Push(6, -30f, Packet).Count);
    }

    [Fact]
    public void ResetPeaks_NachPaket_SetztSpitzenZurueck()
    {
        var gate = Gate();
        gate.Push(1, -50f, Packet);
        Assert.Equal(-50f, gate.MaxInputDb);
        gate.ResetPeaks();
        Assert.Equal(float.NegativeInfinity, gate.MaxInputDb);
        Assert.Equal(float.NegativeInfinity, gate.MaxBlockedDb);
    }

    [Fact]
    public void Konstruktor_Standardwerte_HatKurzeHaltezeit()
    {
        var gate = new VoiceGate<int>();
        Assert.Equal(VoiceGate<int>.DefaultThresholdDb, gate.ThresholdDb);
        Assert.Equal(60, gate.OpenMs);
        Assert.Equal(200, gate.HoldMs);
    }

    [Fact]
    public void LevelDb_Vollausschlag_IstNullDb()
    {
        var pcm = new byte[200];
        for (int i = 0; i < 100; i++)
        {
            short v = (i % 2 == 0) ? short.MaxValue : short.MinValue;
            pcm[2 * i] = (byte)(v & 0xff);
            pcm[2 * i + 1] = (byte)((v >> 8) & 0xff);
        }
        Assert.InRange(VoiceGate<int>.LevelDb(pcm), -0.01f, 0.01f);
        Assert.InRange(VoiceGate<int>.LevelDb(pcm, 12f), 11.99f, 12.01f);
    }

    [Fact]
    public void LevelDb_HalbeAmplitude_IstMinusSechsDb()
    {
        var pcm = new byte[400];
        for (int i = 0; i < 200; i++)
        {
            short v = (short)((i % 2 == 0) ? 16384 : -16384);
            pcm[2 * i] = (byte)(v & 0xff);
            pcm[2 * i + 1] = (byte)((v >> 8) & 0xff);
        }
        Assert.InRange(VoiceGate<int>.LevelDb(pcm), -6.03f, -6.0f);
    }

    [Fact]
    public void LevelDb_StilleUndLeer_IstMinusUnendlich()
    {
        Assert.Equal(float.NegativeInfinity, VoiceGate<int>.LevelDb(new byte[64]));
        Assert.Equal(float.NegativeInfinity, VoiceGate<int>.LevelDb(ReadOnlySpan<byte>.Empty));
    }
}
