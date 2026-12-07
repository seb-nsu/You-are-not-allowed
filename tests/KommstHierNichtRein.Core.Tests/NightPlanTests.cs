using System;
using System.Linq;
using KommstHierNichtRein.Core.Match;
using Xunit;

namespace KommstHierNichtRein.Core.Tests;

public class NightPlanTests
{
    [Theory]
    [InlineData(1, "A")]
    [InlineData(2, "WA")]
    [InlineData(3, "WPA")]
    [InlineData(4, "WWPA")]
    [InlineData(5, "WWPPA")]
    [InlineData(8, "WWWWPPPA")]
    public void Acts_VerteiltRundenWieImKonzept(int rounds, string expected)
    {
        var text = new string(NightPlan.Acts(rounds).Select(a => a switch
        {
            Act.WarmUp => 'W',
            Act.PeakTime => 'P',
            _ => 'A',
        }).ToArray());

        Assert.Equal(expected, text);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(-1, 3)]
    [InlineData(3, 3)]
    public void ActOf_UngueltigeRunde_WirftFehler(int round, int rounds)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => NightPlan.ActOf(round, rounds));
    }
}
