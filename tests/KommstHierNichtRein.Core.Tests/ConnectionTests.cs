using System;
using System.Collections.Generic;
using System.Linq;
using KommstHierNichtRein.Core.Cards;
using KommstHierNichtRein.Core.Match;
using KommstHierNichtRein.Core.Net;
using KommstHierNichtRein.Core.Round;
using Xunit;

namespace KommstHierNichtRein.Core.Tests;

/// <summary>Reconnect, Türsteher-Abbruch und Host-Migration (Umsetzungsplan 3.6).</summary>
public class ConnectionTests
{
    private static readonly DeckSet Decks = StartDeckTests.LoadStartDeck();

    private static MatchEngine Engine(int players) => new(Decks, MatchEngineTests.Players(players), new MatchSettings { Seed = 11 });

    private static void AdvanceTo(MatchEngine e, RoundPhase phase)
    {
        for (int i = 0; i < 50 && e.Round.Phase != phase; i++) Assert.True(e.Apply(new Advance { PlayerId = e.HostId }).Ok);
        Assert.Equal(phase, e.Round.Phase);
    }

    [Fact]
    public void Abwesender_Gast_WirdBeimPlaedoyerUebersprungen()
    {
        var e = Engine(5);
        AdvanceTo(e, RoundPhase.LineUp);
        string away = e.Round.Queue[0];
        e.SetAway(away, true);
        Assert.True(e.State.Players.Single(p => p.Id == away).Away);
        AdvanceTo(e, RoundPhase.Plea);
        Assert.Equal(1, e.Round.Current);
    }

    [Fact]
    public void Gast_GehtWaehrendSeinesPlaedoyers_NaechsterIstDran()
    {
        var e = Engine(4);
        AdvanceTo(e, RoundPhase.Plea);
        string speaking = e.Round.Queue[e.Round.Current];
        e.SetAway(speaking, true);
        Assert.Equal(1, e.Round.Current);
        Assert.Equal(RoundPhase.Plea, e.Round.Phase);
    }

    [Fact]
    public void Alle_Gaeste_Weg_GehtDirektZumUrteil()
    {
        var e = Engine(3);
        AdvanceTo(e, RoundPhase.LineUp);
        foreach (var g in e.Round.Queue) e.SetAway(g, true);
        AdvanceTo(e, RoundPhase.Verdict);
    }

    [Fact]
    public void Tuersteher_Weg_RundeOhnePunkte_UndWirdEinmalNachgeholt()
    {
        var e = Engine(4);
        int rounds = e.Rounds;
        string bouncer = e.Round.BouncerId;
        AdvanceTo(e, RoundPhase.Plea);
        e.SetAway(bouncer, true);

        Assert.Equal(rounds + 1, e.Rounds);
        Assert.Equal(bouncer, e.State.Bouncers[^1]);
        Assert.Contains(bouncer, e.State.Postponed);
        Assert.All(e.State.Results[0].Values, v => Assert.Equal(0, v));
        Assert.Equal(1, e.Round.Index);
        Assert.Equal(RoundPhase.Draft, e.Round.Phase);

        // Kommt er nicht wieder, wird seine Nachhol-Runde ein zweites Mal abgebrochen, aber nicht noch mal angehängt.
        for (int i = 0; i < 500 && !e.State.Finished; i++) e.Apply(new Advance { PlayerId = e.HostId });
        Assert.True(e.State.Finished);
        Assert.Equal(rounds + 1, e.Rounds);
        Assert.Equal(e.Rounds, e.State.Results.Count);
    }

    [Fact]
    public void Tuersteher_KommtZurueck_SpieltNachholRunde()
    {
        var e = Engine(4);
        string bouncer = e.Round.BouncerId;
        e.SetAway(bouncer, true);
        e.SetAway(bouncer, false);
        for (int i = 0; i < 500 && e.Round.Index < e.Rounds - 1; i++) e.Apply(new Advance { PlayerId = e.HostId });
        Assert.Equal(bouncer, e.Round.BouncerId);
        Assert.False(e.Round.Aborted);
    }

    [Fact]
    public void Resume_UebernimmtSichtbarenZustand()
    {
        var e = Engine(5);
        AdvanceTo(e, RoundPhase.Plea);
        var mirror = StateJson.Clone(e.State);
        var resumed = MatchEngine.Resume(Decks, mirror);
        Assert.Equal(StateJson.Serialize(e.State), StateJson.Serialize(resumed.State));
        resumed.TakeOver("p2", "p1");
        Assert.Equal("p2", resumed.HostId);
        Assert.Equal("p1", resumed.State.Successors[^1]);
        Assert.Equal(1, resumed.State.Migrations);
        for (int i = 0; i < 500 && !resumed.State.Finished; i++) resumed.Apply(new Advance { PlayerId = resumed.HostId });
        Assert.True(resumed.State.Finished);
        // Keine Auftragskarte doppelt, obwohl die Stapel neu gemischt wurden.
        Assert.Equal(resumed.State.UsedOrders.Count, resumed.State.UsedOrders.Distinct().Count());
    }

    [Fact]
    public void Sicht_ZeigtKeineGezogenenAuftraege()
    {
        var e = Engine(3);
        Assert.NotEmpty(e.State.UsedOrders);
        Assert.Empty(StateJson.ViewFor(e.State, e.Round.Queue[0]).UsedOrders);
    }

    // ---------- über das Netz ----------

    private sealed class Table
    {
        public readonly LoopbackNetwork Net = new();
        public HostSession Host;
        public readonly Dictionary<string, ClientSession> Clients = new();
        public readonly Dictionary<string, LoopbackTransport> Transports = new();

        public Table(int players)
        {
            var t = Net.Join("host");
            Transports["host"] = t;
            Host = new HostSession(t, Decks, "Host");
            for (int i = 1; i < players; i++) Join($"c{i}");
            Net.PollAll();
            Host.Start(new MatchSettings { Seed = 21 });
            Net.PollAll();
        }

        public ClientSession Join(string id, string? hostId = null)
        {
            var t = Net.Join(id);
            Transports[id] = t;
            var c = new ClientSession(t, hostId ?? Host.Engine?.HostId ?? "host", id);
            c.TakeOver += (mirror, old) => Host = HostSession.Resume(t, Decks, mirror, old);
            Clients[id] = c;
            return c;
        }

        public void Drop(string id)
        {
            Transports[id].Dispose();
            Transports.Remove(id);
            Clients.Remove(id);
            Net.PollAll();
        }

        public void Step()
        {
            var host = Host.Engine!;
            foreach (var c in Clients.Values.Where(c => c.Id != host.HostId && c.State is not null))
                foreach (var cmd in SimpleBot.Act(c.Id, c.State!)) c.Send(cmd);
            foreach (var cmd in SimpleBot.Act(host.HostId, Host.View!)) Host.Apply(cmd);
            Net.PollAll();
            Host.Tick(0.5);
            Net.PollAll();
        }

        public void AssertInSync()
        {
            var state = Host.Engine!.State;
            foreach (var c in Clients.Values.Where(c => c.Id != state.Successors[0] && Transports.ContainsKey(c.Id)))
            {
                var expected = StateJson.ViewFor(state, c.Id);
                var actual = StateJson.Clone(c.State!);
                expected.Round.Remaining = actual.Round.Remaining = 0;
                Assert.Equal(StateJson.Serialize(expected), StateJson.Serialize(actual));
            }
        }
    }

    [Fact]
    public void Netz_GastFliegtRausUndKommtZurueck()
    {
        var t = new Table(5);
        string guest = t.Host.Engine!.Round.Queue.First(id => id != "host");
        t.Drop(guest);
        Assert.True(t.Host.Engine.State.Players.Single(p => p.Id == guest).Away);

        for (int i = 0; i < 20; i++) t.Step();
        var back = t.Join(guest, "host");
        t.Net.PollAll();
        Assert.Null(back.LastError);
        Assert.False(t.Host.Engine.State.Players.Single(p => p.Id == guest).Away);
        Assert.NotNull(back.State);

        for (int i = 0; i < 20_000 && !t.Host.Engine.State.Finished; i++) t.Step();
        Assert.True(t.Host.Engine.State.Finished);
        t.AssertInSync();
    }

    [Theory]
    [InlineData(4)]
    [InlineData(6)]
    public void Netz_HostFaelltAus_NaechsterUebernimmtUndNachtEndet(int players)
    {
        var t = new Table(players);
        for (int i = 0; i < 40; i++) t.Step();
        var old = t.Host;
        string successor = old.Engine!.State.Successors.First(id => id != "host");
        Assert.NotNull(t.Clients[successor].Mirror);

        old.Detach();
        t.Drop("host");
        Assert.NotSame(old, t.Host);
        Assert.Equal(successor, t.Host.Engine!.HostId);
        Assert.True(t.Host.Engine.State.Players.Single(p => p.Id == "host").Away);
        Assert.All(t.Clients.Values.Where(c => c.Id != successor), c => Assert.Equal(successor, c.HostId));

        t.Clients.Remove(successor);
        for (int i = 0; i < 20_000 && !t.Host.Engine.State.Finished; i++) t.Step();
        Assert.True(t.Host.Engine.State.Finished);
        Assert.Equal(1, t.Host.Engine.State.Migrations);
        t.AssertInSync();
    }

    [Fact]
    public void Netz_ZweiHostsFallenNacheinanderAus()
    {
        var t = new Table(6);
        for (int i = 0; i < 30; i++) t.Step();
        string first = t.Host.Engine!.HostId;
        t.Drop(first);
        string second = t.Host.Engine!.HostId;
        Assert.NotEqual(first, second);
        t.Clients.Remove(second);
        for (int i = 0; i < 30; i++) t.Step();
        t.Drop(second);
        string third = t.Host.Engine!.HostId;
        Assert.NotEqual(second, third);
        t.Clients.Remove(third);
        for (int i = 0; i < 20_000 && !t.Host.Engine.State.Finished; i++) t.Step();
        Assert.True(t.Host.Engine.State.Finished);
        Assert.Equal(2, t.Host.Engine.State.Migrations);
    }

    /// <summary>
    /// Chaos-Verbindungstest (Umsetzungsplan 3.7): Bots schicken neben normalen Zügen Unsinn, und zufällig fliegen
    /// Gäste und der Host raus und kommen nach ein paar Schritten zurück. Die Nacht muss trotzdem zu Ende gehen, und
    /// alle verbundenen Clients müssen am Ende genau die geschwärzte Host-Sicht haben.
    /// </summary>
    [Theory]
    [InlineData(1, 4)]
    [InlineData(2, 5)]
    [InlineData(3, 6)]
    [InlineData(4, 6)]
    [InlineData(5, 8)]
    [InlineData(6, 8)]
    public void Chaos_HostUndGaesteFliegenRausUndKommenZurueck(int seed, int players)
    {
        var rng = new Random(seed);
        var t = new Table(players);
        var away = new Dictionary<string, int>();
        int drops = 0, hostDrops = 0;

        for (int step = 0; step < 30_000 && !t.Host.Engine!.State.Finished; step++)
        {
            string hostId = t.Host.Engine.HostId;
            t.Clients.Remove(hostId);

            foreach (var (id, back) in away.Where(a => a.Value <= step).ToList())
            {
                away.Remove(id);
                t.Join(id, hostId);
                t.Net.PollAll();
            }

            int connected = t.Transports.Count;
            if (connected > 3 && rng.Next(60) == 0)
            {
                string victim = rng.Next(4) == 0 ? hostId : t.Transports.Keys.Where(id => id != hostId).OrderBy(_ => rng.Next()).First();
                var before = t.Host;
                if (victim == hostId) { t.Host.Detach(); hostDrops++; }
                t.Drop(victim);
                if (victim == hostId && ReferenceEquals(before, t.Host))
                    Assert.Fail($"Kein Nachfolger hat übernommen, Schritt {step}: succ [{string.Join(",", before.Engine!.State.Successors)}] away [{string.Join(",", before.Engine.State.Players.Where(p => p.Away).Select(p => p.Id))}] transports [{string.Join(",", t.Transports.Keys)}] errors [{string.Join(";", t.Clients.Values.Select(c => c.Id + "=" + c.LastError + "/mirror " + (c.Mirror is null ? "-" : c.Mirror.Version.ToString()) + "/host " + c.HostId))}] ver {before.Engine.State.Version}");
                drops++;
                away[victim] = step + 5 + rng.Next(40);
                continue;
            }

            foreach (var c in t.Clients.Values.Where(c => c.State is not null && rng.Next(4) == 0).ToList())
                c.Send(ChaosBot.Next(rng, c.Id, c.State!));
            t.Step();
        }

        Assert.True(t.Host.Engine!.State.Finished, $"Nacht nicht fertig ({drops} Abbrüche, {hostDrops} davon Host)");
        Assert.True(drops > 0);
        Assert.Equal(hostDrops, t.Host.Engine.State.Migrations);
        foreach (var id in away.Keys) t.Join(id, t.Host.Engine.HostId);
        t.Clients.Remove(t.Host.Engine.HostId);
        t.Net.PollAll();
        t.AssertInSync();
    }

    [Fact]
    public void Kick_InDerLobby_KommtNichtWiederRein()
    {
        var net = new LoopbackNetwork();
        var host = new HostSession(net.Join("host"), Decks, "Host");
        var trollTransport = net.Join("troll");
        var troll = new ClientSession(trollTransport, "host", "Troll");
        var ok = new ClientSession(net.Join("ok"), "host", "Ok");
        net.PollAll();
        Assert.Equal(3, host.Lobby.Count);

        Assert.True(host.Kick("troll"));
        net.PollAll();
        Assert.True(troll.Kicked);
        Assert.DoesNotContain(host.Lobby, p => p.Id == "troll");
        Assert.DoesNotContain(ok.Lobby, p => p.Id == "troll");

        trollTransport.Dispose();
        net.PollAll();
        var back = new ClientSession(net.Join("troll"), "host", "Troll");
        net.PollAll();
        Assert.True(back.Kicked);
        Assert.DoesNotContain(host.Lobby, p => p.Id == "troll");
        Assert.False(host.Kick("host"));
    }

    [Fact]
    public void Kick_MittenInDerNacht_BleibtWegUndWirdNieHost()
    {
        var t = new Table(5);
        for (int i = 0; i < 10; i++) t.Step();
        string troll = t.Host.Engine!.State.Successors.First(id => id != "host");
        Assert.True(t.Host.Kick(troll));
        t.Net.PollAll();
        Assert.True(t.Clients[troll].Kicked);
        Assert.Contains(troll, t.Host.Engine.State.Banned);
        Assert.True(t.Host.Engine.State.Players.Single(p => p.Id == troll).Away);
        t.Drop(troll);

        var back = t.Join(troll, "host");
        t.Net.PollAll();
        Assert.True(back.Kicked);
        Assert.True(t.Host.Engine.State.Players.Single(p => p.Id == troll).Away);
        t.Drop(troll);

        // Host fällt aus: Der Rausgeworfene steht vorn in der Nachfolge, übernimmt aber nicht.
        t.Host.Detach();
        t.Drop("host");
        Assert.NotEqual(troll, t.Host.Engine!.HostId);
        Assert.Contains(troll, t.Host.Banned);
        t.Clients.Remove(t.Host.Engine.HostId);
        for (int i = 0; i < 20_000 && !t.Host.Engine.State.Finished; i++) t.Step();
        Assert.True(t.Host.Engine.State.Finished);
        t.AssertInSync();
    }
}
