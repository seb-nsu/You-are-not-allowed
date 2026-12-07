using System.Collections.Generic;
using GdUnit4;
using KommstHierNichtRein.Core.Match;
using KommstHierNichtRein.Core.Round;
using KommstHierNichtRein.Core.Streaming;
using KommstHierNichtRein.Match;
using KommstHierNichtRein.Streaming;
using static GdUnit4.Assertions;

namespace KommstHierNichtRein.Tests;

/// <summary>Streamer-Modus (5.4): Chatstimmen landen als Wertung in der Partie.</summary>
[TestSuite]
[RequireGodotRuntime]
public class StreamerModeTest
{
    private static (LocalMatch Match, StreamerMode Streamer) NewMatch()
    {
        var match = AutoFree(new LocalMatch(4, 7) { StreamerMode = true, StreamSafe = true })!;
        match._Ready();
        var streamer = AutoFree(new StreamerMode(match, null))!;
        streamer._Ready();
        return (match, streamer);
    }

    private static void AdvanceToReview(LocalMatch match)
    {
        for (int i = 0; i < 50 && match.View.Round.Phase != RoundPhase.Review; i++) match.Send(new Advance());
    }

    [TestCase]
    public void Add_VorDerReview_ZaehltNicht()
    {
        // Vorbereiten
        var (match, streamer) = NewMatch();
        // Ausführen
        streamer.Add(new ChatLine("anna", "!1"));
        streamer._Process(1);
        // Prüfen
        AssertThat(match.View.Round.ChatVotes).IsTrue();
        AssertThat(streamer.VoteOpen).IsFalse();
        AssertThat(match.View.Round.ChatTally.Count).IsEqual(0);
    }

    [TestCase]
    public void Add_InDerReview_SchicktWertungAnDiePartie()
    {
        // Vorbereiten
        var (match, streamer) = NewMatch();
        AdvanceToReview(match);
        var queue = new List<string>(match.View.Round.Queue);
        // Ausführen
        streamer.Add(new ChatLine("anna", "!2"));
        streamer.Add(new ChatLine("ben", "!2"));
        streamer.Add(new ChatLine("cem", "!1"));
        streamer._Process(1);
        // Prüfen
        AssertThat(streamer.VoteOpen).IsTrue();
        AssertThat(match.View.Round.ChatTally[queue[1]]).IsEqual(2);
        AssertThat(match.View.Round.ChatTally[queue[0]]).IsEqual(1);
    }
}
