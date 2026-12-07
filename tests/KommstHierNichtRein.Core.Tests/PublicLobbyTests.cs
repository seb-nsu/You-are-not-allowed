using System.Collections.Generic;
using KommstHierNichtRein.Core.Net;
using Xunit;

namespace KommstHierNichtRein.Core.Tests;

/// <summary>Öffentliche Lobbys mit Filter nach Sprache und Alter (Umsetzungsplan 5.5).</summary>
public class PublicLobbyTests
{
    private const int Proto = 4;

    private static LobbyListing Lobby(ulong id, string lang = "de", LobbyAge age = LobbyAge.Ab16, int members = 3, int protocol = Proto) =>
        new(id, "Host" + id, lang, age, protocol, members, 8);

    [Theory]
    [InlineData("de_DE", "de")]
    [InlineData("DE", "de")]
    [InlineData("en-US", "en")]
    [InlineData("fr_FR", "en")]
    [InlineData("", "en")]
    [InlineData(null, "en")]
    public void Sprache_WirdAufKartensprachenGekuerzt(string? locale, string expected) =>
        Assert.Equal(expected, LobbyTags.NormalizeLanguage(locale));

    [Fact]
    public void Daten_HinUndZurueck()
    {
        var data = new LobbyTags("de_AT", LobbyAge.StreamSafe).ToData(Proto, "Sebastian");
        var lobby = LobbyListing.Parse(42, k => data.TryGetValue(k, out var v) ? v : "", 2, 8);

        Assert.Equal(new LobbyListing(42, "Sebastian", "de", LobbyAge.StreamSafe, Proto, 2, 8), lobby);
        Assert.Equal(6, lobby!.FreeSlots);
    }

    [Theory]
    [InlineData(LobbyTags.GameKey, "abc")]
    [InlineData(LobbyTags.PublicKey, "")]
    [InlineData(LobbyTags.AgeKey, "18")]
    [InlineData(LobbyTags.LanguageKey, "fr")]
    public void Parse_VerwirftFremdeOderKaputteLobbys(string key, string value)
    {
        var data = new Dictionary<string, string>(new LobbyTags("en", LobbyAge.Ab16).ToData(Proto, "x")) { [key] = value };
        Assert.Null(LobbyListing.Parse(1, k => data.TryGetValue(k, out var v) ? v : "", 1, 8));
    }

    [Fact]
    public void Parse_OhneHostNameZeigtFragezeichen()
    {
        var data = new Dictionary<string, string>(new LobbyTags("en", LobbyAge.Ab16).ToData(Proto, ""));
        Assert.Equal("?", LobbyListing.Parse(1, k => data.TryGetValue(k, out var v) ? v : "", 1, 8)!.Host);
    }

    [Fact]
    public void Filter_SpracheAlterVersionUndPlatz()
    {
        var lobbies = new[]
        {
            Lobby(1),
            Lobby(2, lang: "en"),
            Lobby(3, age: LobbyAge.StreamSafe),
            Lobby(4, protocol: Proto - 1),
            Lobby(5, members: 8),
            Lobby(6, members: 5),
        };

        Assert.Equal(new ulong[] { 6, 1 }, Ids(new LobbyFilter("de", LobbyAge.Ab16).Apply(lobbies, Proto)));
        Assert.Equal(new ulong[] { 6, 1, 3 }, Ids(new LobbyFilter("de", null).Apply(lobbies, Proto)));
        Assert.Equal(new ulong[] { 3 }, Ids(new LobbyFilter(null, LobbyAge.StreamSafe).Apply(lobbies, Proto)));
        Assert.Equal(new ulong[] { 6, 1, 2, 3 }, Ids(LobbyFilter.Any.Apply(lobbies, Proto)));
    }

    [Fact]
    public void Filter_DoppelteTreffer_NurEinmal() =>
        Assert.Single(LobbyFilter.Any.Apply(new[] { Lobby(7), Lobby(7) }, Proto));

    [Fact]
    public void Alterscodes()
    {
        Assert.Equal(LobbyAge.Ab16, LobbyTags.ParseAge(LobbyTags.AgeCode(LobbyAge.Ab16)));
        Assert.Equal(LobbyAge.StreamSafe, LobbyTags.ParseAge(LobbyTags.AgeCode(LobbyAge.StreamSafe)));
        Assert.Null(LobbyTags.ParseAge(null));
    }

    private static ulong[] Ids(IReadOnlyList<LobbyListing> list)
    {
        var ids = new ulong[list.Count];
        for (int i = 0; i < list.Count; i++) ids[i] = list[i].Id;
        return ids;
    }
}
