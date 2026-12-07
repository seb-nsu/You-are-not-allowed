using KommstHierNichtRein.Core.Streaming;
using Xunit;

namespace KommstHierNichtRein.Core.Tests;

/// <summary>Twitch-IRC und Chat-Abstimmung des Streamer-Modus (Umsetzungsplan 5.4).</summary>
public class TwitchChatTests
{
    [Theory]
    [InlineData("SebNSU", "sebnsu")]
    [InlineData("#seb_nsu", "seb_nsu")]
    [InlineData("https://www.twitch.tv/Seb_NSU", "seb_nsu")]
    [InlineData("@abc", "abc")]
    [InlineData("ab", null)]
    [InlineData("seb nsu", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void NormalizeChannel_Eingaben_LiefernKanalOderNull(string? input, string? expected) =>
        Assert.Equal(expected, TwitchIrc.NormalizeChannel(input));

    [Fact]
    public void Handshake_AnonymUndNurLesend()
    {
        var lines = TwitchIrc.Handshake("sebnsu", 4711);
        Assert.Equal("PASS SCHMOOPIIE", lines[0]);
        Assert.StartsWith("NICK justinfan", lines[1]);
        Assert.Equal("JOIN #sebnsu", lines[2]);
    }

    [Fact]
    public void Reply_Ping_GibtPong()
    {
        Assert.Equal("PONG :tmi.twitch.tv", TwitchIrc.Reply("PING :tmi.twitch.tv"));
        Assert.Null(TwitchIrc.Reply(":tmi.twitch.tv 001 justinfan1 :Welcome"));
    }

    [Theory]
    [InlineData(":anna!anna@anna.tmi.twitch.tv PRIVMSG #sebnsu :!2\r\n", "anna", "!2")]
    [InlineData("@badge-info=;color=#FF0000 :Ben!ben@ben.tmi.twitch.tv PRIVMSG #sebnsu :hallo :) !1", "ben", "hallo :) !1")]
    public void Parse_Chatzeile_LiefertNutzerUndText(string line, string user, string text) =>
        Assert.Equal(new ChatLine(user, text), TwitchIrc.Parse(line));

    [Theory]
    [InlineData(":tmi.twitch.tv 001 justinfan1 :Welcome")]
    [InlineData("PING :tmi.twitch.tv")]
    [InlineData(":anna!anna@anna.tmi.twitch.tv JOIN #sebnsu")]
    [InlineData("@nur-tags")]
    public void Parse_Andere_Null(string line) => Assert.Null(TwitchIrc.Parse(line));

    [Theory]
    [InlineData("!1", 1)]
    [InlineData(" !3 der war gut", 3)]
    [InlineData("! 2", 2)]
    [InlineData("!12", null)]
    [InlineData("!2x", null)]
    [InlineData("2", null)]
    [InlineData("!", null)]
    public void Number_Befehle(string text, int? expected) => Assert.Equal(expected, ChatFavoriteVote.Number(text));

    [Fact]
    public void Abstimmung_EineStimmeProZuschauer_NeueErsetztAlte()
    {
        var vote = new ChatFavoriteVote();
        Assert.False(vote.Add(new ChatLine("anna", "!1")));
        vote.Start(new[] { "g1", "g2", "g3" });

        Assert.True(vote.Add(new ChatLine("anna", "!1")));
        Assert.False(vote.Add(new ChatLine("anna", "!1")));
        Assert.True(vote.Add(new ChatLine("ben", "!1")));
        Assert.True(vote.Add(new ChatLine("anna", "!3")));
        Assert.False(vote.Add(new ChatLine("cem", "!4")));
        Assert.False(vote.Add(new ChatLine("cem", "gute Runde")));

        Assert.Equal(1, vote.Tally()["g1"]);
        Assert.Equal(1, vote.Tally()["g3"]);
        vote.Stop();
        Assert.False(vote.Add(new ChatLine("dora", "!2")));
        vote.Start(new[] { "g1" });
        Assert.Empty(vote.Tally());
    }
}
