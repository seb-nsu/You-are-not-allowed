using System;
using System.Linq;
using System.Text;
using KommstHierNichtRein.Core.Cards;
using KommstHierNichtRein.Core.Match;
using KommstHierNichtRein.Core.Net;
using KommstHierNichtRein.Core.Round;
using Xunit;

namespace KommstHierNichtRein.Core.Tests;

/// <summary>Snapshot, Schwärzung, Protokoll und eine ganze Partie über das Loopback-Netz (Umsetzungsplan 1.1, 1.10).</summary>
public class NetTests
{
    private static readonly DeckSet Decks = StartDeckTests.LoadStartDeck();

    [Fact]
    public void Snapshot_RundreiseUndUnter8KB()
    {
        var e = new MatchEngine(Decks, MatchEngineTests.Players(8), new MatchSettings { Seed = 1, ShortNight = false });
        int largest = 0;
        while (!e.State.Finished)
        {
            largest = Math.Max(largest, StateJson.Serialize(e.State).Length);
            e.Apply(new Advance { PlayerId = e.HostId });
        }
        var copy = StateJson.Clone(e.State);

        Assert.True(largest < StateJson.MaxSnapshotBytes, $"Snapshot {largest} Bytes");
        Assert.Equal(e.State.Version, copy.Version);
        Assert.Equal(e.State.Players.Select(p => p.Score), copy.Players.Select(p => p.Score));
        Assert.Equal(e.State.Round.Act, copy.Round.Act);
        Assert.Contains("\"phase\":\"done\"", Encoding.UTF8.GetString(StateJson.Serialize(e.State)));
    }

    [Fact]
    public void Sicht_SchwaerztGeheimes()
    {
        var e = new MatchEngine(Decks, MatchEngineTests.Players(5), new MatchSettings { Seed = 2 });
        var guest = e.Round.Queue[0];
        var other = e.Round.Queue[1];

        var guestView = StateJson.ViewFor(e.State, guest);
        var bouncerView = StateJson.ViewFor(e.State, e.Round.BouncerId);

        Assert.Null(guestView.Round.OrderId);
        Assert.Empty(guestView.Round.GuessOptions);
        Assert.Equal(e.Round.OrderId, bouncerView.Round.OrderId);
        var mine = guestView.Round.Guests.Single(g => g.PlayerId == guest);
        var theirs = guestView.Round.Guests.Single(g => g.PlayerId == other);
        Assert.NotNull(mine.GoalId);
        Assert.Equal(2, mine.ExcuseOptions.Count);
        Assert.Null(theirs.GoalId);
        Assert.Empty(theirs.ExcuseOptions);
        Assert.Equal(e.Round.Guests.Single(g => g.PlayerId == other).RoleId, theirs.RoleId);
        Assert.NotNull(guestView.Players.Single(p => p.Id == guest).JokerId);
        Assert.Null(guestView.Players.Single(p => p.Id == other).JokerId);
        Assert.NotNull(e.Round.OrderId); // Original bleibt unverändert
    }

    [Fact]
    public void Sicht_ZeigtAuftragUndZieleInDerReview()
    {
        var e = new MatchEngine(Decks, MatchEngineTests.Players(4), new MatchSettings { Seed = 3 });
        while (e.Round.Phase != RoundPhase.Plea) e.Apply(new Advance { PlayerId = e.HostId });
        var q = e.Round.Queue;
        e.Apply(new PlaceBet(true) { PlayerId = q[1] });
        e.Apply(new PlaceBet(false) { PlayerId = q[2] });
        Assert.Single(StateJson.ViewFor(e.State, q[1]).Round.Bets);

        while (e.Round.Phase != RoundPhase.Review) e.Apply(new Advance { PlayerId = e.HostId });
        e.Apply(new VoteFavorite(q[0]) { PlayerId = q[1] });
        var view = StateJson.ViewFor(e.State, q[0]);

        Assert.Equal(e.Round.OrderId, view.Round.OrderId);
        Assert.All(view.Round.Guests, g => Assert.NotNull(g.GoalId));
        Assert.Equal(2, view.Round.Bets.Count);
        Assert.Empty(view.Round.FavoriteVotes);
    }

    [Fact]
    public void Protokoll_KodiertBefehleUndVerwirftMuell()
    {
        var bytes = Protocol.Encode(new CommandMessage(new Admit(new[] { "a", "b" }) { PlayerId = "boese" }));
        var json = Encoding.UTF8.GetString(bytes);
        var back = Assert.IsType<CommandMessage>(Protocol.Decode(bytes));

        Assert.DoesNotContain("boese", json);
        Assert.Equal(new[] { "a", "b" }, Assert.IsType<Admit>(back.Command).GuestIds);
        Assert.Null(Protocol.Decode(Encoding.UTF8.GetBytes("kein json")));
        Assert.Null(Protocol.Decode(Encoding.UTF8.GetBytes("{\"t\":\"gibts_nicht\"}")));
        Assert.IsType<EndPlea>(Assert.IsType<CommandMessage>(Protocol.Decode(Protocol.Encode(new CommandMessage(new EndPlea())))).Command);
    }

    [Fact]
    public void Loopback_StelltZuUndMeldetAbgaenge()
    {
        var net = new LoopbackNetwork { DropEveryUnreliable = 2 };
        var a = net.Join("a");
        var b = net.Join("b");
        string? joined = null, left = null;
        int got = 0;
        a.PeerJoined += p => joined = p;
        a.PeerLeft += p => left = p;
        a.Received += (_, _) => got++;

        b.Send("a", new byte[] { 1 });
        b.Send("a", new byte[] { 2 }, Channel.Unreliable);
        b.Send("a", new byte[] { 3 }, Channel.Unreliable);
        b.Send("x", new byte[] { 4 });
        Assert.Equal(0, got);
        net.PollAll();

        Assert.Equal("b", joined);
        Assert.Equal(2, got);
        Assert.Equal(new[] { "b" }, a.Peers);
        Assert.Throws<ArgumentException>(() => net.Join("a"));

        b.Dispose();
        b.Dispose();
        net.PollAll();
        Assert.Equal("b", left);
        Assert.Empty(b.Peers);
        Assert.Throws<ObjectDisposedException>(() => b.Send("a", new byte[] { 1 }));
    }

    [Fact]
    public void Lobby_NimmtSpielerAufUndLehntAbNachDemStart()
    {
        var net = new LoopbackNetwork();
        var host = new HostSession(net.Join("host"), Decks, "Host");
        var c1 = new ClientSession(net.Join("c1"), "host", "Eins");
        var c2t = net.Join("c2");
        var c2 = new ClientSession(c2t, "host", "Zwei");
        net.PollAll();
        Assert.Equal(new[] { "host", "c1", "c2" }, host.Lobby.Select(p => p.Id));
        Assert.Equal(3, c1.Lobby.Count);
        Assert.False(host.Apply(new EndPlea()).Ok);
        c1.Send(new EndPlea());
        net.PollAll();
        Assert.NotNull(c1.LastError);

        c2t.Dispose();
        net.PollAll();
        Assert.Equal(2, host.Lobby.Count);
        var c2b = new ClientSession(net.Join("c2b"), "host", "Zwei");
        var late = net.Join("late");
        net.PollAll();
        host.Start(new MatchSettings { Seed = 4 });
        Assert.Throws<InvalidOperationException>(() => host.Start());
        var lateClient = new ClientSession(late, "host", "Spät");
        net.PollAll();
        Assert.Equal("Die Partie läuft schon.", lateClient.LastError);
        late.Send("host", Encoding.UTF8.GetBytes("murks"));
        net.PollAll();
        Assert.Equal("Unbekannte Nachricht.", lateClient.LastError);
        Assert.NotNull(c2b.State);
        Assert.NotNull(host.View);
    }

    [Fact]
    public void Lobby_FalscheVersionUndVolleLobby()
    {
        var net = new LoopbackNetwork();
        var host = new HostSession(net.Join("host"), Decks, "Host");
        var clients = Enumerable.Range(0, 8).Select(i => new ClientSession(net.Join($"c{i}"), "host", $"C{i}")).ToList();
        var odd = net.Join("odd");
        string? error = null;
        odd.Received += (_, d) => error = (Protocol.Decode(d) as ErrorMessage)?.Reason;
        odd.Send("host", Protocol.Encode(new HelloMessage("Alt", Protocol.Version + 1)));
        net.PollAll();

        Assert.Equal(8, host.Lobby.Count);
        Assert.Equal("Die Lobby ist voll.", clients[7].LastError);
        Assert.Equal("Andere Spielversion.", error);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(6)]
    [InlineData(8)]
    public void Partie_UeberDasNetzMitBotsBisZurSiegerehrung(int players)
    {
        var net = new LoopbackNetwork();
        var host = new HostSession(net.Join("host"), Decks, "Host");
        var clients = Enumerable.Range(1, players - 1).Select(i => new ClientSession(net.Join($"c{i}"), "host", $"Bot {i}")).ToList();
        net.PollAll();
        host.Start(new MatchSettings { Seed = players });
        net.PollAll();

        for (int step = 0; step < 20_000 && !host.Engine!.State.Finished; step++)
        {
            foreach (var c in clients)
                foreach (var cmd in SimpleBot.Act(c.Id, c.State!)) c.Send(cmd);
            foreach (var cmd in SimpleBot.Act("host", host.View!)) host.Apply(cmd);
            net.PollAll();
            host.Tick(0.5);
            net.PollAll();
        }

        var state = host.Engine!.State;
        Assert.True(state.Finished);
        Assert.All(clients, c => Assert.True(c.State!.Finished));
        Assert.All(clients, c => Assert.Equal(state.Vips, c.State!.Vips));
        Assert.Equal(host.Engine.Rounds, state.Results.Count);
        Assert.True(host.LargestSnapshot < StateJson.MaxSnapshotBytes, $"Snapshot {host.LargestSnapshot} Bytes");
        Assert.True(state.Players.Sum(p => p.Score) > 0);
    }

    [Fact]
    public void Revanche_StartetNeueNachtUndClientsFolgen()
    {
        var net = new LoopbackNetwork();
        var host = new HostSession(net.Join("host"), Decks, "Host");
        var clients = Enumerable.Range(1, 3).Select(i => new ClientSession(net.Join($"c{i}"), "host", $"Bot {i}")).ToList();
        net.PollAll();
        for (int night = 1; night <= 2; night++)
        {
            host.Start(new MatchSettings { Seed = night });
            net.PollAll();
            Assert.All(clients, c => Assert.Equal(night, c.State!.Night));
            Assert.Throws<InvalidOperationException>(() => host.Start());
            for (int step = 0; step < 20_000 && !host.Engine!.State.Finished; step++)
            {
                foreach (var c in clients)
                    foreach (var cmd in SimpleBot.Act(c.Id, c.State!)) c.Send(cmd);
                foreach (var cmd in SimpleBot.Act("host", host.View!)) host.Apply(cmd);
                net.PollAll();
                host.Tick(0.5);
                net.PollAll();
            }
            Assert.All(clients, c => Assert.True(c.State!.Finished));
        }
        Assert.Equal(2, host.Nights);
    }

    [Fact]
    public void ChaosBots_BringenHostNichtAusDemTritt()
    {
        var rng = new Random(5);
        var net = new LoopbackNetwork();
        var host = new HostSession(net.Join("host"), Decks, "Host");
        var transports = Enumerable.Range(1, 5).Select(i => net.Join($"c{i}")).ToList();
        var clients = transports.Select((t, i) => new ClientSession(t, "host", $"Bot {i + 1}")).ToList();
        net.PollAll();
        host.Start(new MatchSettings { Seed = 3, ShortNight = false });
        net.PollAll();
        int checks = 0;
        for (int step = 0; step < 40_000 && !host.Engine!.State.Finished; step++)
        {
            for (int i = 0; i < clients.Count; i++)
            {
                var c = clients[i];
                if (rng.Next(3) == 0) c.Send(ChaosBot.Next(rng, c.Id, c.State!));
                else foreach (var cmd in SimpleBot.Act(c.Id, c.State!)) c.Send(cmd);
                if (rng.Next(50) == 0) transports[i].Send("host", ChaosBot.Garbage(rng));
            }
            foreach (var cmd in SimpleBot.Act("host", host.View!)) host.Apply(cmd);
            net.PollAll();
            host.Tick(0.5);
            net.PollAll();
            foreach (var c in clients)
            {
                // Restzeit tickt beim Host weiter, ohne dass ein Snapshot rausgeht; alles andere muss gleich sein.
                var expected = StateJson.ViewFor(host.Engine.State, c.Id);
                var actual = StateJson.Clone(c.State!);
                expected.Round.Remaining = actual.Round.Remaining = 0;
                Assert.Equal(StateJson.Serialize(expected), StateJson.Serialize(actual));
                checks++;
            }
        }
        Assert.True(host.Engine!.State.Finished);
        Assert.Equal(6, host.Engine.Rounds);
        Assert.True(checks > 100);
    }
}
