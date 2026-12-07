using KommstHierNichtRein.Core.Voice;
using Xunit;

namespace KommstHierNichtRein.Core.Tests;

public class ScreamGuardTests
{
    private static void Talk(ScreamGuard g, float db, double seconds)
    {
        for (double t = 0; t < seconds; t += 0.02) g.Feed(db, 0.02);
    }

    [Fact]
    public void NormalesSprechen_BleibtUngedrosselt()
    {
        var g = new ScreamGuard();
        Talk(g, -20f, 30);
        Assert.False(g.Hoarse);
        Assert.Equal(0f, g.GainDb);
    }

    [Fact]
    public void KurzerJubel_DrosseltNicht()
    {
        var g = new ScreamGuard();
        Talk(g, -20f, 5);
        Talk(g, -2f, 0.8);
        Talk(g, -20f, 5);
        Assert.False(g.Hoarse);
    }

    [Fact]
    public void DauerhaftesSchreien_DrosseltAuf25Prozent()
    {
        var g = new ScreamGuard();
        Talk(g, -2f, 3);
        Assert.True(g.Hoarse);
        Assert.Equal(-12f, g.GainDb);
    }

    [Fact]
    public void Drossel_HaeltMindestensFuenfzehnSekunden_UndEndetBeiNormalemSprechen()
    {
        var g = new ScreamGuard();
        Talk(g, -2f, 3);
        Talk(g, -20f, 10);
        Assert.True(g.Hoarse);
        Talk(g, -20f, 6);
        Assert.False(g.Hoarse);
    }

    [Fact]
    public void WerWeiterSchreit_BleibtHeiser()
    {
        var g = new ScreamGuard();
        Talk(g, -2f, 20);
        Assert.True(g.Hoarse);
    }

    [Fact]
    public void Stille_ZaehltNichtAlsSprechzeit()
    {
        var g = new ScreamGuard();
        Talk(g, -60f, 10);
        Talk(g, -2f, 1);
        Assert.False(g.Hoarse);
    }
}
