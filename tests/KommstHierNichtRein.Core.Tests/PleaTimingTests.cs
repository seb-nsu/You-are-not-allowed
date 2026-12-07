using System;
using KommstHierNichtRein.Core.Round;
using Xunit;

namespace KommstHierNichtRein.Core.Tests;

public class PleaTimingTests
{
    [Theory]
    [InlineData(3, 60, 1)]
    [InlineData(4, 60, 1)]
    [InlineData(5, 45, 2)]
    [InlineData(6, 45, 2)]
    [InlineData(7, 35, 2)]
    [InlineData(8, 35, 2)]
    public void PleaSecondsUndAdmitted_FolgenDerTabelle(int players, int seconds, int admitted)
    {
        Assert.Equal(seconds, PleaTiming.PleaSeconds(players));
        Assert.Equal(admitted, PleaTiming.Admitted(players));
        Assert.Equal(players - 1, PleaTiming.Guests(players));
    }

    [Theory]
    [InlineData(3, 170)]
    [InlineData(5, 230)]
    [InlineData(8, 295)]
    public void RoundSeconds_PasstZumZeitbudget(int players, int seconds)
    {
        // Konzept 3.4: 3 Spieler ≈ 2:50, 5 Spieler ≈ 3:50, 8 Spieler ≈ 4:55
        Assert.Equal(seconds, PleaTiming.RoundSeconds(players));
    }

    [Theory]
    [InlineData(2)]
    [InlineData(9)]
    public void PleaSeconds_SpielerzahlAusserhalb_WirftFehler(int players)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PleaTiming.PleaSeconds(players));
    }
}
