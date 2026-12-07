using System.IO;
using System.Linq;
using KommstHierNichtRein.Core.Cards;
using KommstHierNichtRein.Core.Clubs;
using Xunit;

namespace KommstHierNichtRein.Core.Tests;

/// <summary>Lighting-Presets und Neonschilder der Clubs (Umsetzungsplan 3.4).</summary>
public class ClubLookTests
{
    private static string Looks() => File.ReadAllText(Path.Combine(StartDeckTests.DataDir(), "clubs", ClubLooks.File));

    private static string[] Palette() =>
        File.ReadAllLines(Path.Combine(StartDeckTests.DataDir(), "..", "..", "docs", "art", "palette-32.hex"));

    [Fact]
    public void JederClubHatEinPresetInPalettenfarben()
    {
        var looks = ClubLooks.Read(Looks());
        var clubs = StartDeckTests.LoadStartDeck().Clubs;

        Assert.Empty(ClubLooks.Check(looks, clubs, Palette()));
        Assert.Equal(clubs.Count, looks.Count);
        Assert.All(looks.Values, l => Assert.NotEmpty(l.Icon));
    }

    [Fact]
    public void Palette_Hat32Farben() => Assert.Equal(32, Palette().Count(l => l.Trim().Length == 6));

    [Fact]
    public void HoechstensEinClubFlackertDauerhaft() =>
        Assert.True(ClubLooks.Read(Looks()).Values.Count(l => l.Flicker >= 0.5f) <= 1);

    [Fact]
    public void Check_MeldetFehlendeClubsUndFremdeFarben()
    {
        var looks = ClubLooks.Read(Json("club.a", "123456"));
        var clubs = new[]
        {
            new Club("club.a", new("A", "A"), new("r", "r"), System.Array.Empty<string>(), true),
            new Club("club.b", new("B", "B"), new("r", "r"), System.Array.Empty<string>(), true),
        };

        var errors = ClubLooks.Check(looks, clubs, new[] { "ff2e88", "#F6F2EA", "" });

        Assert.Contains(errors, e => e.Contains("club.b") && e.Contains("kein"));
        Assert.Contains(errors, e => e.Contains("123456"));
        Assert.Single(ClubLooks.Check(looks, clubs.Take(1), new[] { "ff2e88", "f6f2ea" }));
        Assert.Contains(ClubLooks.Check(looks, clubs.Skip(1), new[] { "ff2e88", "f6f2ea", "123456" }), e => e.Contains("ohne Club"));
    }

    [Theory]
    [InlineData("{}", "looks")]
    [InlineData("nicht json", "JSON")]
    [InlineData("""{"looks":[{"club":"club.a"}]}""", "sign")]
    public void Read_FehlerNenntDieUrsache(string json, string expected)
    {
        var e = Assert.Throws<CardDataException>(() => ClubLooks.Read(json));
        Assert.Contains(expected, e.Message);
    }

    [Fact]
    public void Read_PrueftWerte()
    {
        Assert.Contains("Farbe", Assert.Throws<CardDataException>(() => ClubLooks.Read(Json("club.a", "zzzzzz"))).Message);
        Assert.Contains("Schild", Assert.Throws<CardDataException>(() => ClubLooks.Read(Json("club.a", "ff2e88", sign: "VIEL ZU LANGES SCHILD"))).Message);
        Assert.Contains("flicker", Assert.Throws<CardDataException>(() => ClubLooks.Read(Json("club.a", "ff2e88", flicker: "2"))).Message);
        Assert.Contains("außerhalb", Assert.Throws<CardDataException>(() => ClubLooks.Read(Json("club.a", "ff2e88", icon: "[[[0,0],[9,9]]]"))).Message);
        Assert.Contains("zwei Punkte", Assert.Throws<CardDataException>(() => ClubLooks.Read(Json("club.a", "ff2e88", icon: "[[[0,0]]]"))).Message);
        Assert.Contains("[x, y]", Assert.Throws<CardDataException>(() => ClubLooks.Read(Json("club.a", "ff2e88", icon: "[[[0],[1,1]]]"))).Message);
        Assert.Contains("doppelt", Assert.Throws<CardDataException>(() => ClubLooks.Read(
            "{\"looks\":[" + Inner("club.a", "ff2e88") + "," + Inner("club.a", "ff2e88") + "]}")).Message);
    }

    [Fact]
    public void Fallback_NutztDenClubnamen()
    {
        var look = ClubLooks.Fallback("club.x", new("X", "X"));
        Assert.Equal("X", look.Sign.De);
        Assert.Empty(look.Icon);
    }

    private static string Json(string club, string primary, string sign = "CLUB", string flicker = "0", string icon = "[[[0,0],[6,6]]]") =>
        "{\"looks\":[" + Inner(club, primary, sign, flicker, icon) + "]}";

    private static string Inner(string club, string primary, string sign = "CLUB", string flicker = "0", string icon = "[[[0,0],[6,6]]]") =>
        $$"""{"club":"{{club}}","sign":{"de":"{{sign}}","en":"{{sign}}"},"primary":"{{primary}}","secondary":"f6f2ea","spot":"f6f2ea","spot_energy":6,"ambient_energy":1,"fog_density":0.01,"flicker":{{flicker}},"icon":{{icon}}}""";
}
