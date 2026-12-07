using System;
using System.Collections.Generic;
using System.Linq;
using KommstHierNichtRein.Core.Match;
using KommstHierNichtRein.Core.Net;
using Xunit;

namespace KommstHierNichtRein.Core.Tests;

/// <summary>Host über zwei Netze zugleich (Steam für Menschen, Loopback für Bots), hier mit zwei Loopback-Netzen.</summary>
public class MuxTransportTests
{
    [Fact]
    public void Mux_LeitetJePeerAnDasRichtigeNetz()
    {
        var humans = new LoopbackNetwork();
        var bots = new LoopbackNetwork();
        using var host = new MuxTransport(humans.Join("host"), bots.Join("host"));
        var human = humans.Join("mensch");
        var bot = bots.Join("bot1");
        var joined = new List<string>();
        var got = new List<(string, byte)>();
        host.PeerJoined += joined.Add;
        host.Received += (p, d) => got.Add((p, d[0]));
        var botGot = new List<byte>();
        var humanGot = new List<byte>();
        bot.Received += (_, d) => botGot.Add(d[0]);
        human.Received += (_, d) => humanGot.Add(d[0]);

        host.Poll();
        Assert.Equal(new[] { "bot1", "mensch" }, joined.OrderBy(x => x));
        Assert.Equal(new[] { "bot1", "mensch" }, host.Peers.OrderBy(x => x));
        Assert.Equal("host", host.LocalPeerId);

        host.Send("bot1", new byte[] { 1 });
        host.Send("mensch", new byte[] { 2 }, Channel.Unreliable);
        host.Send("niemand", new byte[] { 3 });
        bot.Send("host", new byte[] { 4 });
        human.Send("host", new byte[] { 5 });
        humans.PollAll();
        bots.PollAll();
        host.Poll();

        Assert.Equal(new byte[] { 1 }, botGot);
        Assert.Equal(new byte[] { 2 }, humanGot);
        Assert.Contains(("bot1", (byte)4), got);
        Assert.Contains(("mensch", (byte)5), got);

        var left = new List<string>();
        host.PeerLeft += left.Add;
        human.Dispose();
        host.Poll();
        Assert.Equal(new[] { "mensch" }, left);
    }

    [Fact]
    public void Mux_BrauchtGleicheIdUndMindestensEinNetz()
    {
        var net = new LoopbackNetwork();
        Assert.Throws<ArgumentException>(() => new MuxTransport());
        Assert.Throws<ArgumentException>(() => new MuxTransport(net.Join("a"), net.Join("b")));
    }

    [Fact]
    public void Mux_HostMitMenschUndBotsSpieltPartie()
    {
        var humans = new LoopbackNetwork();
        var bots = new LoopbackNetwork();
        var host = new HostSession(new MuxTransport(humans.Join("host"), bots.Join("host")), StartDeckTests.LoadStartDeck(), "Host");
        var clients = new List<ClientSession>
        {
            new(humans.Join("mensch"), "host", "Mensch"),
            new(bots.Join("bot1"), "host", "Bot"),
        };
        void Pump() { for (int i = 0; i < 5; i++) { humans.PollAll(); bots.PollAll(); } }
        Pump();
        Assert.Equal(3, host.Lobby.Count);

        host.Start(new MatchSettings { Seed = 4 });
        Pump();
        for (int step = 0; step < 5000 && !host.Engine!.State.Finished; step++)
        {
            foreach (var c in clients.Where(c => c.State is not null))
                foreach (var cmd in SimpleBot.Act(c.Id, c.State!)) c.Send(cmd);
            foreach (var cmd in SimpleBot.Act("host", host.View!)) host.Apply(cmd);
            Pump();
            host.Tick(1);
            Pump();
        }
        Assert.True(host.Engine!.State.Finished);
        Assert.All(clients, c => Assert.True(c.State!.Finished));
    }
}
