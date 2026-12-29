using System;
using System.Collections.Generic;
using System.Linq;
using KommstHierNichtRein.Core.Cards;
using KommstHierNichtRein.Core.Match;
using KommstHierNichtRein.Core.Net;
using KommstHierNichtRein.Core.Progress;
using KommstHierNichtRein.Core.Round;
using Xunit;

namespace KommstHierNichtRein.Core.Tests;

/// <summary>
/// Partien über eine schlechte Leitung: <see cref="LatencyTransport"/> über dem Loopback-Netz mit künstlicher Uhr, also
/// ohne echtes Warten und bei gleichem Seed immer gleich. Verzögerung gilt je Richtung.
/// </summary>
public class BadLineTests
{
    private static readonly DeckSet Decks = StartDeckTests.LoadStartDeck();

    /// <summary>Host und Gäste, jeder hinter seiner eigenen schlechten Leitung.</summary>
    private sealed class Line
    {
        public const double StepMs = 50;
        private readonly LoopbackNetwork _net = new();
        private readonly double _delay, _jitter;
        private readonly int _seed;
        private readonly Dictionary<string, LatencyTransport> _transports = new();
        private readonly Dictionary<string, (int Night, int Version)> _acted = new();
        private readonly Dictionary<string, double> _pleaSince = new();
        private readonly FreezeWatch _freeze = new(10);
        /// <summary>Zuletzt geprüfter Stand; unveränderte Stände noch einmal zu vergleichen kostet nur Zeit.</summary>
        private readonly Dictionary<string, MatchState> _checked = new();
        private (HostSession? Host, int Night, int Version) _audited;
        private MatchState? _hostView;
        private int _joins;

        public double NowMs { get; private set; }
        public HostSession Host { get; private set; }
        public MatchAudit Audit { get; } = new();
        public Dictionary<string, ClientSession> Clients { get; } = new();
        /// <summary>Gäste, die nichts mehr empfangen, aber verbunden bleiben.</summary>
        public HashSet<string> Frozen { get; } = new();
        public int SyncChecks { get; private set; }
        /// <summary>Jeden Befehl so oft schicken (ungeduldige Klicks).</summary>
        public int Repeat { get; init; } = 1;
        /// <summary>So lange redet, wer dran ist.</summary>
        public double PleaMs { get; init; } = 3000;
        /// <summary>Gesetzt: Gäste schicken zwischendurch auch Unsinn und zünden Karten (<see cref="ChaosBot"/>).</summary>
        public Random? Chaos { get; init; }

        public Line(int players, double delay, double jitter, int seed = 1)
        {
            (_delay, _jitter, _seed) = (delay, jitter, seed);
            Host = new HostSession(Open("host"), Decks, "Host");
            // Nacheinander, damit die Reihenfolge in der Lobby (und damit das Austeilen) nicht an der Leitung hängt.
            for (int i = 1; i < players; i++)
            {
                Join($"c{i}");
                Until(() => Host.Lobby.Count == i + 1);
            }
        }

        public void Start(int seed)
        {
            Host.Start(new MatchSettings { Seed = seed });
            Pump(1000);
        }

        public MatchState State => Host.Engine!.State;

        private LatencyTransport Open(string id) =>
            _transports[id] = new LatencyTransport(_net.Join(id), () => NowMs, _delay, _jitter, seed: _seed * 100 + _joins++);

        public ClientSession Join(string id)
        {
            var t = Open(id);
            var c = new ClientSession(t, Host.Engine?.HostId ?? "host", id);
            c.TakeOver += (mirror, old) =>
            {
                Host = HostSession.Resume(t, Decks, mirror, old);
                Clients.Remove(id);
            };
            Clients[id] = c;
            _acted.Remove(id);
            _freeze.Forget(id);
            return c;
        }

        public void Raw(string id, NetMessage message) => _transports[id].Send(State.Successors[0], Protocol.Encode(message));

        public void Drop(string id)
        {
            _transports[id].Dispose();
            _transports.Remove(id);
            Clients.Remove(id);
            _freeze.Forget(id);
        }

        /// <summary>Uhr ein Stück weiter, Pakete zustellen, Host-Zeit laufen lassen, alles prüfen.</summary>
        public void Pump(double ms = StepMs)
        {
            for (double done = 0; done < ms; done += StepMs)
            {
                NowMs += StepMs;
                foreach (var (id, t) in _transports.ToList()) if (!Frozen.Contains(id)) t.Poll();
                Host.Tick(StepMs / 1000);
                if (Host.Engine is not null) Check();
            }
        }

        public void Until(Func<bool> done, double limitMs = 60_000)
        {
            for (double end = NowMs + limitMs; !done();)
            {
                Assert.True(NowMs < end, "Zeitlimit");
                Pump();
            }
        }

        /// <summary>Bots handeln wie Menschen: je Stand einmal, und wer vorspricht, redet eine Weile.</summary>
        public void Act()
        {
            foreach (var c in Clients.Values.Where(c => c.State is not null && !Frozen.Contains(c.Id)).ToList())
            {
                if (Chaos?.Next(30) == 0) c.Send(ChaosBot.Next(Chaos, c.Id, c.State!));
                foreach (var cmd in Choose(c.Id, c.State!))
                    for (int i = 0; i < Repeat; i++) c.Send(cmd);
            }
            if (_hostView is null || _hostView.Night != State.Night || _hostView.Version != State.Version) _hostView = Host.View!;
            foreach (var cmd in Choose(State.Successors[0], _hostView)) Host.Apply(cmd);
        }

        private IEnumerable<GameCommand> Choose(string me, MatchState view)
        {
            var r = view.Round;
            bool mine = !view.Finished && r.Phase == RoundPhase.Plea && r.Queue[r.Current] == me;
            string key = $"{me}/{view.Night}/{r.Index}/{r.Current}";
            if (mine)
            {
                if (!_pleaSince.TryGetValue(key, out double since)) _pleaSince[key] = NowMs;
                else if (NowMs - since >= PleaMs) { _pleaSince[key] = double.MaxValue; return new[] { new EndPlea() }; }
                return Array.Empty<GameCommand>();
            }
            if (_acted.TryGetValue(me, out var last) && last == (view.Night, view.Version)) return Array.Empty<GameCommand>();
            _acted[me] = (view.Night, view.Version);
            return SimpleBot.Act(me, view).ToList();
        }

        public void PlayNight()
        {
            for (int i = 0; i < 60_000 && !State.Finished; i++) { Act(); Pump(); }
            Assert.True(State.Finished, $"Nacht nicht fertig: Runde {State.RoundIndex}, {State.Round.Phase}");
            Until(() => Clients.Values.All(c => c.State is { Finished: true }));
        }

        private void Check()
        {
            var now = (Host, State.Night, State.Version);
            if (_audited != now) Assert.Null(Audit.Observe(State));
            _audited = now;
            foreach (var c in Clients.Values)
            {
                if (c.HostId != State.Successors[0]) continue;
                Assert.Null(_freeze.Check(c.Id, c.State, State, NowMs / 1000));
                if (c.State is null || c.State.Night != State.Night || c.State.Version != State.Version) continue;
                if (_checked.TryGetValue(c.Id, out var known) && ReferenceEquals(known, c.State)) continue;
                AssertSame(c);
                _checked[c.Id] = c.State;
            }
        }

        public void AssertSame(ClientSession c)
        {
            var expected = StateJson.ViewFor(State, c.Id);
            var actual = StateJson.Clone(c.State!);
            expected.Round.Remaining = actual.Round.Remaining = 0;
            Assert.Equal(StateJson.Serialize(expected), StateJson.Serialize(actual));
            SyncChecks++;
        }
    }

    private static string Results(MatchState s) =>
        string.Join(" | ", s.Results.Select(r => string.Join(" ", r.OrderBy(p => p.Key).Select(p => $"{p.Key}={p.Value}")))) + " VIP " + string.Join(",", s.Vips);

    [Theory]
    [InlineData(4, 60, 20)]
    [InlineData(5, 150, 100)]
    [InlineData(8, 300, 250)]
    public void Partie_EndetMitDemselbenErgebnisWieOhneVerzoegerung(int players, double delay, double jitter)
    {
        var good = new Line(players, 0, 0);
        good.Start(31);
        good.PlayNight();
        var bad = new Line(players, delay, jitter);
        bad.Start(31);
        bad.PlayNight();

        Assert.Equal(Results(good.State), Results(bad.State));
        Assert.True(bad.State.Results.Sum(r => r.Values.Sum()) > 0);
        Assert.True(bad.SyncChecks > 100);
        foreach (var c in bad.Clients.Values) bad.AssertSame(c);
    }

    [Fact]
    public void DoppeltGeschickteBefehle_GebenKeineDoppeltenPunkte()
    {
        var once = new Line(5, 120, 80);
        once.Start(8);
        once.PlayNight();
        var twice = new Line(5, 120, 80) { Repeat = 2 };
        twice.Start(8);
        twice.PlayNight();
        Assert.Equal(Results(once.State), Results(twice.State));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void Gaeste_UndHost_FliegenBeiSchlechterLeitungRausUndKommenZurueck(int seed)
    {
        var rng = new Random(seed);
        var line = new Line(6, 150, 120, seed) { Chaos = new Random(seed) };
        line.Start(seed);
        var away = new Dictionary<string, double>();
        int drops = 0, hostDrops = 0;
        for (int i = 0; i < 80_000 && !line.State.Finished; i++)
        {
            foreach (var (id, back) in away.Where(a => a.Value <= line.NowMs).ToList())
            {
                away.Remove(id);
                line.Join(id);
            }
            if (away.Count < 2 && rng.Next(400) == 0)
            {
                string host = line.State.Successors[0];
                string victim = rng.Next(4) == 0 ? host : line.Clients.Keys.OrderBy(_ => rng.Next()).First();
                line.Drop(victim);
                drops++;
                if (victim == host)
                {
                    hostDrops++;
                    line.Until(() => line.State.Successors[0] != host);
                }
                away[victim] = line.NowMs + 500 + rng.Next(8000);
            }
            line.Act();
            line.Pump();
        }
        Assert.True(line.State.Finished);
        Assert.True(drops > 2, $"nur {drops} Abbrüche");
        Assert.Equal(hostDrops, line.State.Migrations);
        Assert.Contains(line.State.Players, p => p.JokerUsed);
        line.Until(() => line.Clients.Values.All(c => c.State is { Finished: true }));
        foreach (var c in line.Clients.Values) line.AssertSame(c);
    }

    /// <summary>Türsteher und Gast beenden das Plädoyer gleichzeitig: Der Nächste darf trotzdem reden.</summary>
    [Fact]
    public void PlaedoyerZweimalBeendet_UeberspringtNiemanden()
    {
        var line = new Line(6, 200, 0);
        line.Start(FirstSeedWithClientBouncerAndSpeaker(6));
        var r = line.State.Round;
        line.Until(() => line.State.Round.Phase == RoundPhase.Plea && line.Clients.Values.All(c => c.State!.Version == line.State.Version));
        string speaker = r.Queue[line.State.Round.Current];
        line.Clients[speaker].Send(new EndPlea());
        line.Pump();
        // Der Türsteher sieht noch den alten Stand und drückt auch.
        line.Clients[r.BouncerId].Send(new EndPlea());
        line.Pump(1000);
        Assert.Equal(RoundPhase.Plea, line.State.Round.Phase);
        Assert.Equal(1, line.State.Round.Current);
    }

    /// <summary>Ein Tipp gilt dem Gast, den der Spieler beim Klicken vor sich hatte, nicht dem nächsten.</summary>
    [Fact]
    public void VerspaeteterTipp_LandetNichtBeimNaechstenGast()
    {
        var line = new Line(6, 200, 0);
        line.Start(FirstSeedWithClientBouncerAndSpeaker(6));
        line.Until(() => line.State.Round.Phase == RoundPhase.Plea && line.Clients.Values.All(c => c.State!.Version == line.State.Version));
        var r = line.State.Round;
        string bettor = r.Queue.Skip(2).First(id => id != "host");
        line.Clients[bettor].Send(new PlaceBet(true));
        Assert.True(line.Host.Engine!.Apply(new EndPlea { PlayerId = r.BouncerId }).Ok);
        line.Pump(1000);
        Assert.Empty(line.State.Round.Bets);
        Assert.NotNull(line.Clients[bettor].LastError);

        line.Clients[bettor].Send(new PlaceBet(true));
        line.Pump(1000);
        Assert.Equal(line.State.Round.Queue[1], Assert.Single(line.State.Round.Bets).TargetId);
    }

    /// <summary>Ältere Clients schicken den Bezug nicht mit; ihre Befehle gelten wie bisher.</summary>
    [Fact]
    public void BefehlOhneBezug_GiltWeiter()
    {
        var line = new Line(6, 0, 0);
        line.Start(FirstSeedWithClientBouncerAndSpeaker(6));
        line.Until(() => line.State.Round.Phase == RoundPhase.Plea);
        var r = line.State.Round;
        string speaker = r.Queue[0];
        line.Raw(speaker, new CommandMessage(new EndPlea()));
        line.Pump(200);
        Assert.Equal(1, line.State.Round.Current);
        // Ein Bezug auf eine andere Nacht oder Runde passt nie, auch wenn der Gast stimmt.
        line.Raw(r.BouncerId, new CommandMessage(new EndPlea(), PleaRef.Of(line.State) with { Night = 9 }));
        line.Raw(r.BouncerId, new CommandMessage(new EndPlea(), PleaRef.Of(line.State) with { Round = 9 }));
        line.Pump(200);
        Assert.Equal(1, line.State.Round.Current);
    }

    /// <summary>Verbrauchtes bleibt nach einem Abbruch verbraucht (Gegenprobe zu <see cref="MatchAudit"/> ohne Netz).</summary>
    [Fact]
    public void Rueckkehr_GibtNichtsVerbrauchtesZurueck()
    {
        var engine = Engine(5);
        string guest = engine.Round.Queue[0];
        var me = engine.State.Players.Single(p => p.Id == guest);
        me.JokerUsed = me.GoalSwapUsed = me.ComplaintUsed = true;
        var audit = new MatchAudit();
        Assert.Null(audit.Observe(engine.State));
        engine.SetAway(guest, true);
        Assert.Null(audit.Observe(engine.State));
        engine.SetAway(guest, false);
        Assert.Null(audit.Observe(engine.State));
        Assert.False(me.Away);
    }

    /// <summary>Wer rausgeworfen wurde, kommt auch über den Weg des Wiedereintritts nicht zurück (3.8).</summary>
    [Fact]
    public void Gebannter_BleibtNachWiedereintrittWeg()
    {
        var engine = Engine(5);
        string guest = engine.Round.Queue[0];
        engine.Ban(guest);
        engine.SetAway(guest, false);
        Assert.True(engine.State.Players.Single(p => p.Id == guest).Away);
    }

    /// <summary>
    /// Fällt jeder Türsteher in jeder Runde aus, wird jede Runde genau einmal nachgeholt (E-14 a). Alle haben 0 Punkte,
    /// also sind bei Gleichstand alle VIP.
    /// </summary>
    [Fact]
    public void AlleTuersteherFallenAus_JedeRundeEinmalNachgeholt_AlleVip()
    {
        var engine = Engine(4);
        int rounds = engine.Rounds;
        var audit = new MatchAudit();
        for (int i = 0; i < 100 && !engine.State.Finished; i++)
        {
            string bouncer = engine.Round.BouncerId;
            engine.SetAway(bouncer, true);
            engine.SetAway(bouncer, false);
            Assert.Null(audit.Observe(engine.State));
        }
        Assert.True(engine.State.Finished);
        Assert.Equal(rounds + 4, engine.State.Results.Count);
        Assert.Equal(engine.State.Players.Select(p => p.Id).OrderBy(p => p), engine.State.Vips.OrderBy(p => p));
    }

    private static MatchEngine Engine(int players) => new(Decks,
        Enumerable.Range(0, players).Select(i => ($"p{i}", $"P{i}")).ToList(), new MatchSettings { Seed = 7 });

    private static int FirstSeedWithClientBouncerAndSpeaker(int players) => Enumerable.Range(1, 200).First(seed =>
    {
        var ids = Enumerable.Range(0, players).Select(i => i == 0 ? ("host", "Host") : ($"c{i}", $"c{i}")).ToList();
        var r = new MatchEngine(Decks, ids, new MatchSettings { Seed = seed }).Round;
        return r.BouncerId != "host" && r.Queue[0] != "host" && r.Queue[1] != "host";
    });

    [Fact]
    public void Wiedereintritt_BringtNichtsZurueckUndZaehltNichtsDoppelt()
    {
        var line = new Line(5, 120, 60);
        line.Start(12);
        while (line.State.Results.Count < 2) { line.Act(); line.Pump(); }
        var before = StateJson.Clone(line.State).Players;
        string guest = line.State.Round.Queue.First(id => id != "host");
        line.Drop(guest);
        line.Pump(1000);
        Assert.True(line.State.Players.Single(p => p.Id == guest).Away);
        var back = line.Join(guest);
        line.Until(() => back.State is not null);
        line.Pump(1000);

        var me = line.State.Players.Single(p => p.Id == guest);
        var old = before.Single(p => p.Id == guest);
        Assert.False(me.Away);
        Assert.Equal((old.Score, old.Appearances, old.Admitted, old.JokerId, old.JokerUsed), (me.Score, me.Appearances, me.Admitted, me.JokerId, me.JokerUsed));
        line.PlayNight();
    }

    /// <summary>Wer nach dem Ende der Nacht neu beitritt, sieht das Ergebnis noch einmal, bekommt aber keine zweite Erfahrung.</summary>
    [Fact]
    public void Wiedereintritt_NachDerNacht_VerbuchtErfahrungNurEinmal()
    {
        var line = new Line(4, 100, 50);
        line.Start(5);
        line.PlayNight();
        var profile = new CareerProfile();
        profile.AddMatch(line.Clients["c1"].State!, "c1");
        int xp = profile.Xp;
        Assert.True(xp > 0);

        line.Drop("c1");
        line.Pump(1000);
        var back = line.Join("c1");
        line.Until(() => back.State is { Finished: true });
        profile = CareerProfile.FromJson(profile.ToJson());
        profile.AddMatch(back.State!, "c1");
        Assert.Equal((xp, 1), (profile.Xp, profile.Matches));

        line.Start(5);
        line.PlayNight();
        profile.AddMatch(line.Clients["c1"].State!, "c1");
        Assert.Equal(2, profile.Matches);
    }

    [Fact]
    public void EingefrorenerGast_FaelltAuf()
    {
        var line = new Line(5, 80, 40);
        line.Start(3);
        line.Frozen.Add(line.State.Round.Queue.First(id => id != "host"));
        var error = Assert.ThrowsAny<Xunit.Sdk.XunitException>(() => { for (int i = 0; i < 2000; i++) { line.Act(); line.Pump(); } });
        Assert.Contains("eingefroren", error.Message);
    }

    [Fact]
    public void FreezeWatch_LaesstPaketeUnterwegsZu()
    {
        var watch = new FreezeWatch(5);
        var host = new MatchState { Night = 1, Version = 10 };
        var seen = new MatchState { Night = 1, Version = 9 };
        Assert.Null(watch.Check("a", seen, host, 0));
        Assert.Null(watch.Check("a", seen, host, 5));
        Assert.NotNull(watch.Check("a", seen, host, 5.1));
        seen.Version = 10;
        Assert.Null(watch.Check("a", seen, host, 6));
        // Steht auch der Host, ist niemand eingefroren.
        Assert.Null(watch.Check("a", seen, host, 60));
        host.Version = 11;
        Assert.Null(watch.Check("a", seen, host, 64));
        // Nie ein Stand angekommen
        Assert.Null(watch.Check("b", null, host, 0));
        Assert.NotNull(watch.Check("b", null, host, 9));
        watch.Forget("b");
        Assert.Null(watch.Check("b", null, host, 20));
    }

    [Fact]
    public void MatchAudit_FindetDoppeltePunkteUndZurueckgegebenes()
    {
        static MatchState State()
        {
            var s = new MatchState { Night = 1, RoundIndex = 1, Bouncers = { "a", "b" } };
            s.Players.Add(new PlayerState { Id = "a", Score = 3, JokerUsed = true, GoalSwapUsed = true, ComplaintUsed = true, Appearances = 1 });
            s.Players.Add(new PlayerState { Id = "b" });
            s.Results.Add(new Dictionary<string, int> { ["a"] = 3, ["b"] = 0 });
            return s;
        }
        string? After(Action<MatchState> change)
        {
            var audit = new MatchAudit();
            Assert.Null(audit.Observe(State()));
            var next = State();
            change(next);
            return audit.Observe(next);
        }

        Assert.Null(After(_ => { }));
        Assert.Contains("6 Punkte", After(s => s.Players[0].Score = 6));
        Assert.Contains("Abrechnungen", After(s => { s.Players[0].Score = 6; s.Results.Add(s.Results[0]); }));
        Assert.Contains("ohne Abrechnung", After(s => { s.Players[0].Score = 6; s.Results[0]["a"] = 6; }));
        Assert.Contains("Auftritt", After(s => s.Players[0].Appearances = 2));
        Assert.Contains("Joker", After(s => s.Players[0].JokerUsed = false));
        Assert.Contains("Geheimziel", After(s => s.Players[0].GoalSwapUsed = false));
        Assert.Contains("Beschwerde", After(s => s.Players[0].ComplaintUsed = false));
        Assert.Null(After(s => { s.Migrations = 1; s.Players[0].JokerUsed = false; }));
    }

    [Fact]
    public void LatencyTransport_HaeltReihenfolgeUndWirftNurUnzuverlaessigesWeg()
    {
        double now = 0;
        var net = new LoopbackNetwork();
        var a = new LatencyTransport(net.Join("a"), () => now, 100, 80, seed: 4);
        var b = new LatencyTransport(net.Join("b"), () => now, 0, 0, lossPercent: 100);
        var got = new List<string>();
        a.PeerJoined += id => got.Add("da:" + id);
        a.PeerLeft += id => got.Add("weg:" + id);
        a.Received += (_, d) => got.Add(d[0].ToString());
        for (byte i = 0; i < 20; i++) b.Send("a", new[] { i });
        b.Send("a", new byte[] { 99 }, Channel.Unreliable);
        Assert.Equal(new[] { "b" }, a.Peers);
        Assert.Equal("a", a.LocalPeerId);
        a.Poll();
        Assert.Empty(got);
        Assert.Equal(21, a.Pending);
        b.Dispose();
        b.Dispose();
        a.Poll();
        now = 400;
        a.Poll();
        Assert.Equal(Enumerable.Range(0, 20).Select(i => i.ToString()).Prepend("da:b").Append("weg:b"), got);
        a.Dispose();
    }

    [Fact]
    public void LatencyTransport_NachDemSchliessenKommtNichtsMehr()
    {
        double now = 0;
        var net = new LoopbackNetwork();
        var a = new LatencyTransport(net.Join("a"), () => now, 10);
        var b = net.Join("b");
        int got = 0;
        a.Received += (_, _) => { got++; a.Dispose(); };
        b.Send("a", new byte[] { 1 });
        b.Send("a", new byte[] { 2 });
        a.Poll();
        now = 50;
        a.Poll();
        Assert.Equal(1, got);
    }
}
