using System;
using System.Collections.Generic;
using System.Linq;
using KommstHierNichtRein.Core.Cards;
using KommstHierNichtRein.Core.Clubs;
using KommstHierNichtRein.Core.Round;
using KommstHierNichtRein.Core.Rules;
using KommstHierNichtRein.Core.Scoring;

namespace KommstHierNichtRein.Core.Match;

/// <summary>
/// Host-autoritative Partie (Umsetzungsplan 1.9): Runden-State-Machine mit Timern, Karten austeilen, Befehle prüfen,
/// abrechnen. Ohne Godot und ohne Netz; <see cref="Net.HostSession"/> hängt es ans Netz, Tests treiben es direkt.
/// Jede Änderung erhöht <see cref="MatchState.Version"/> und meldet sich über <see cref="Changed"/>; das reine
/// Herunterzählen der Timer zählt nicht als Änderung.
/// </summary>
public sealed class MatchEngine
{
    /// <summary>Club, in dem nur Rollen mit dem Tag <c>animal</c> ausgeteilt werden (Konzept 7).</summary>
    public const string ZooClubId = ClubIds.Zoo;

    private readonly DeckSet _decks;
    private readonly MatchSettings _settings;
    private readonly Random _random;
    private readonly Deck<RoleCard> _roles;
    private readonly Deck<ExcuseCard> _excuses;
    private readonly Deck<SecretGoalCard> _goals;
    private readonly Deck<JokerCard> _jokers;
    private readonly Dictionary<string, RoleCard> _roleById;
    private readonly Dictionary<string, JokerCard> _jokerById;
    private readonly Dictionary<string, BouncerOrderCard> _orderById;
    private readonly HashSet<string> _usedOrders = new();

    /// <summary>Extrazeit für das Plädoyer durch den Joker „Zeitlupe“.</summary>
    public const int SlowMotionSeconds = 15;
    /// <summary>Zeit für den nachgelegten Satz und das zweite Urteil (Joker „Zweite Chance“).</summary>
    public const int SecondChanceSeconds = 20;

    public MatchState State { get; private set; }

    /// <summary>Nach jeder Änderung des Zustands.</summary>
    public event Action<MatchState>? Changed;

    public MatchEngine(DeckSet decks, IReadOnlyList<(string Id, string Name)> players, MatchSettings? settings = null)
        : this(decks, settings, (settings ?? new MatchSettings()).Seed)
    {
        if (players.Count < NightPlan.MinPlayers || players.Count > NightPlan.MaxPlayers)
            throw new ArgumentOutOfRangeException(nameof(players), players.Count, "3 bis 8 Spieler");
        if (players.Select(p => p.Id).Distinct().Count() != players.Count)
            throw new ArgumentException("Spieler-IDs müssen eindeutig sein", nameof(players));

        State = new MatchState
        {
            Players = players.Select(p => new PlayerState { Id = p.Id, Name = p.Name, JokerId = _jokers.Draw().Id }).ToList(),
            Successors = players.Select(p => p.Id).ToList(),
            Rope = _settings.Rope,
        };
        int rounds = MatchSettings.RoundsFor(players.Count, _settings.ShortNight);
        State.Bouncers = Shuffled(players.Select(p => p.Id)).Take(rounds).ToList();
        State.Clubs = ClubRotation(rounds);
        StartRound(0);
    }

    private MatchEngine(DeckSet decks, MatchSettings? settings, int seed, MatchState? restored = null)
    {
        _settings = settings ?? new MatchSettings();
        _decks = _settings.StreamSafe ? decks.StreamSafeOnly() : decks;
        _random = new Random(seed);
        _roles = new Deck<RoleCard>(_decks.Roles, _random);
        _excuses = new Deck<ExcuseCard>(_decks.Excuses, _random);
        _goals = new Deck<SecretGoalCard>(_decks.SecretGoals, _random);
        _jokers = new Deck<JokerCard>(_decks.Jokers, _random);
        _roleById = _decks.Roles.ToDictionary(r => r.Id);
        _jokerById = _decks.Jokers.ToDictionary(j => j.Id);
        _orderById = _decks.BouncerOrders.ToDictionary(o => o.Id);
        State = restored!;
        if (restored is not null) _usedOrders.UnionWith(restored.UsedOrders);
    }

    /// <summary>
    /// Host-Migration (3.6): Ein neuer Host setzt die Partie aus dem zuletzt gespiegelten, ungeschwärzten Zustand fort.
    /// Die Stapel werden neu gemischt (Zufall aus Seed, Nacht und Version), alles Sichtbare bleibt, wie es war.
    /// </summary>
    public static MatchEngine Resume(DeckSet decks, MatchState mirror, MatchSettings? settings = null)
    {
        var state = Net.StateJson.Clone(mirror);
        int seed = HashCode.Combine((settings ?? new MatchSettings()).Seed, state.Night, state.Version, state.Migrations);
        return new MatchEngine(decks, settings, seed, state);
    }

    public int Rounds => State.Bouncers.Count;
    public RoundState Round => State.Round;
    public string HostId => State.Successors[0];
    public BouncerOrderCard Order => _orderById[Round.OrderId!];
    public RoleCard RoleOf(string playerId) => _roleById[Guest(playerId)!.RoleId];

    // ---------- Timer ----------

    /// <summary>Lässt <paramref name="seconds"/> Spielzeit vergehen. Abgelaufene Phasen gehen automatisch weiter.</summary>
    public void Tick(double seconds)
    {
        if (State.Finished || seconds <= 0) return;
        Round.Remaining -= seconds;
        bool moved = false;
        int guard = 0;
        while (!State.Finished && Round.Remaining <= 0 && guard++ < 64)
        {
            double overflow = -Round.Remaining;
            Timeout();
            Round.Remaining -= overflow;
            moved = true;
        }
        if (moved) Touch();
    }

    private void Timeout()
    {
        switch (Round.Phase)
        {
            case RoundPhase.Draft:
                foreach (var g in Round.Guests.Where(g => g.ExcuseId is null)) g.ExcuseId = g.ExcuseOptions[0];
                Enter(RoundPhase.LineUp, PleaTiming.LineUpSeconds);
                break;
            case RoundPhase.LineUp:
                Round.Current = -1;
                NextPlea();
                break;
            case RoundPhase.Plea:
                NextPlea();
                break;
            case RoundPhase.Verdict:
                if (Round.SecondChanceId is not null)
                    Decide(Round.Guests.Where(g => g.Admitted && !g.ByCodeword).Select(g => g.PlayerId).ToList());
                else
                    Decide(Shuffled(Round.Queue.Where(id => !Guest(id)!.ByCodeword)).Take(AdmitCount).ToList());
                break;
            case RoundPhase.Stamp:
                Enter(RoundPhase.Guess, _settings.GuessSeconds);
                break;
            case RoundPhase.Guess:
                Enter(RoundPhase.Review, _settings.ReviewSeconds);
                break;
            case RoundPhase.Review:
                Finish();
                break;
        }
    }

    // ---------- Befehle ----------

    /// <summary>Prüft und führt einen Befehl aus. <see cref="GameCommand.PlayerId"/> muss gesetzt sein.</summary>
    public CommandResult Apply(GameCommand command)
    {
        if (State.Finished) return CommandResult.Fail("Die Partie ist vorbei.");
        if (State.Players.All(p => p.Id != command.PlayerId)) return CommandResult.Fail("Unbekannter Spieler.");
        var result = command switch
        {
            ChooseExcuse c => ChooseExcuse(c),
            SwapGoal c => SwapGoal(c),
            EndPlea c => EndPlea(c),
            PlaceBet c => PlaceBet(c),
            PlayCard c => PlayCard(c),
            Admit c => Admit(c),
            ConfirmCodeword c => ConfirmCodeword(c),
            GuessOrder c => GuessOrder(c),
            VoteGoal c => VoteGoal(c),
            VoteComplaint c => VoteComplaint(c),
            VoteFavorite c => VoteFavorite(c),
            ChatFavoriteTally c => c.PlayerId == HostId ? ChatTally(c) : CommandResult.Fail("Nur der Host zählt den Chat."),
            ReportClubRule c => Report(c),
            Advance c => c.PlayerId == HostId ? Do(Timeout) : CommandResult.Fail("Nur der Host kann die Phase beenden."),
            _ => CommandResult.Fail("Unbekannter Befehl."),
        };
        if (result.Ok) Touch();
        return result;
    }

    private CommandResult ChooseExcuse(ChooseExcuse c)
    {
        if (Round.Phase != RoundPhase.Draft) return CommandResult.Fail("Ausreden werden nur im Draft gewählt.");
        var g = Guest(c.PlayerId);
        if (g is null) return CommandResult.Fail("Nur Gäste wählen eine Ausrede.");
        if (c.Option < 0 || c.Option >= g.ExcuseOptions.Count) return CommandResult.Fail("Diese Ausrede gibt es nicht.");
        g.ExcuseId = g.ExcuseOptions[c.Option];
        if (Round.Guests.All(x => x.ExcuseId is not null)) Timeout();
        return CommandResult.Success;
    }

    private CommandResult SwapGoal(SwapGoal c)
    {
        if (Round.Phase != RoundPhase.Draft) return CommandResult.Fail("Geheimziele werden nur im Draft getauscht.");
        var g = Guest(c.PlayerId);
        if (g is null) return CommandResult.Fail("Nur Gäste haben ein Geheimziel.");
        var player = Player(c.PlayerId);
        if (player.GoalSwapUsed) return CommandResult.Fail("Du hast dein Geheimziel in dieser Partie schon getauscht.");
        var taken = Round.Guests.Select(x => x.GoalId).ToHashSet();
        for (int i = 0; i < _decks.SecretGoals.Count; i++)
        {
            var next = _goals.Draw();
            if (taken.Contains(next.Id)) continue;
            g.GoalId = next.Id;
            player.GoalSwapUsed = true;
            return CommandResult.Success;
        }
        return CommandResult.Fail("Kein anderes Geheimziel übrig.");
    }

    private CommandResult EndPlea(EndPlea c)
    {
        if (Round.Phase != RoundPhase.Plea) return CommandResult.Fail("Gerade spricht niemand vor.");
        if (c.PlayerId != Round.BouncerId && c.PlayerId != CurrentGuestId)
            return CommandResult.Fail("Nur der Türsteher oder der Gast an der Tür beendet das Plädoyer.");
        NextPlea();
        return CommandResult.Success;
    }

    /// <summary>
    /// Geheimbund-Keller: Der Türsteher hat das Codewort gehört und bestätigt es stumm. Der Gast ist drin, zusätzlich zu
    /// den Plätzen beim Urteil (E-06 a), aber das zeigt sich erst mit dem Urteil: Sonst wüssten alle Gäste dahinter das
    /// Wort (externe Prüfung 11.12.2026). Das Plädoyer läuft weiter. Wer es sagt, ist egal: Belauschen ist erlaubt.
    /// </summary>
    private CommandResult ConfirmCodeword(ConfirmCodeword c)
    {
        if (Round.Codeword is null) return CommandResult.Fail("Hier gibt es kein Codewort.");
        if (Round.Phase != RoundPhase.Plea) return CommandResult.Fail("Das Codewort zählt nur beim Plädoyer.");
        if (c.PlayerId != Round.BouncerId) return CommandResult.Fail("Nur der Türsteher bestätigt das Codewort.");
        var g = Guest(CurrentGuestId)!;
        if (g.ByCodeword) return CommandResult.Fail("Schon bestätigt.");
        g.ByCodeword = true;
        return CommandResult.Success;
    }

    /// <summary>
    /// Live-Wette (Konzept 5): Getippt wird nur „kommt rein“, und jeder Gast hat so viele Tipps, wie es Plätze gibt.
    /// Wer überall „fliegt raus“ tippte, war früher sicher im Plus (externe Prüfung 11.12.2026).
    /// </summary>
    private CommandResult PlaceBet(PlaceBet c)
    {
        if (Round.Phase != RoundPhase.Plea) return CommandResult.Fail("Wetten gibt es nur während eines Plädoyers.");
        if (Guest(c.PlayerId) is null) return CommandResult.Fail("Nur wartende Gäste wetten.");
        if (!c.In) return CommandResult.Fail("Getippt wird nur auf „kommt rein“.");
        if (c.PlayerId == CurrentGuestId) return CommandResult.Fail("Auf sich selbst wetten geht nicht.");
        if (Round.Bets.Any(b => b.BettorId == c.PlayerId && b.TargetId == CurrentGuestId)) return CommandResult.Fail("Schon gewettet.");
        if (BetsLeft(c.PlayerId) <= 0) return CommandResult.Fail("Keine Tipps mehr übrig.");
        Round.Bets.Add(new Bet(c.PlayerId, CurrentGuestId, c.In));
        return CommandResult.Success;
    }

    private CommandResult PlayCard(PlayCard c)
    {
        var g = Guest(c.PlayerId);
        if (g is null) return CommandResult.Fail("Nur Gäste zünden Karten.");
        var player = Player(c.PlayerId);
        string? cardId = c.Chaos ? (g.ChaosUsed ? null : g.ChaosId) : (player.JokerUsed ? null : player.JokerId);
        if (cardId is null) return CommandResult.Fail(c.Chaos ? "Keine Chaos-Karte übrig." : "Joker schon verbraucht.");
        var card = _jokerById[cardId];
        if (card.Effect == JokerEffect.SecondChance)
        {
            if (Round.Phase != RoundPhase.Stamp) return CommandResult.Fail("Die zweite Chance gibt es nach dem Urteil.");
        }
        else if (Round.Phase is not (RoundPhase.LineUp or RoundPhase.Plea)) return CommandResult.Fail("Karten zündet man in der Schlange.");

        string? target = null;
        switch (card.Effect)
        {
            case JokerEffect.CutInLine:
            {
                var other = c.TargetId is null ? null : Guest(c.TargetId);
                if (other is null || other.PlayerId == c.PlayerId) return CommandResult.Fail("Mit wem willst du tauschen?");
                int mine = Round.Queue.IndexOf(c.PlayerId), theirs = Round.Queue.IndexOf(other.PlayerId);
                if (!Waiting(mine) || !Waiting(theirs)) return CommandResult.Fail("Tauschen geht nur mit Gästen, die noch warten.");
                (Round.Queue[mine], Round.Queue[theirs]) = (Round.Queue[theirs], Round.Queue[mine]);
                target = other.PlayerId;
                break;
            }
            case JokerEffect.IdentityTheft:
            {
                // Nur mitten im Satz (Umsetzungsplan 1.25): Der Vordermann spricht gerade. So gilt das Urteil für die
                // neue Rolle, und niemand klaut eine Rolle, deren Plädoyer schon vorbei ist.
                int mine = Round.Queue.IndexOf(c.PlayerId);
                if (mine == 0) return CommandResult.Fail("Du hast keinen Vordermann.");
                if (Round.Phase != RoundPhase.Plea || Round.Current != mine - 1)
                    return CommandResult.Fail("Klauen geht nur, solange dein Vordermann spricht.");
                var front = Guest(Round.Queue[mine - 1])!;
                (g.RoleId, front.RoleId) = (front.RoleId, g.RoleId);
                (g.ExcuseId, front.ExcuseId) = (front.ExcuseId, g.ExcuseId);
                target = front.PlayerId;
                break;
            }
            case JokerEffect.Raid:
                Round.RevealedRule = _random.Next(2) == 0 ? Order.Ban.Text : Order.Duty.Text;
                break;
            case JokerEffect.SlowMotion:
            {
                if (g.PleaDone) return CommandResult.Fail("Dein Plädoyer ist schon vorbei.");
                if (Round.Phase == RoundPhase.Plea && CurrentGuestId == c.PlayerId) Round.Remaining += SlowMotionSeconds;
                else if (g.SlowMotion) return CommandResult.Fail("Zeitlupe läuft schon.");
                else g.SlowMotion = true;
                break;
            }
            case JokerEffect.SecondChance:
            {
                if (g.Admitted) return CommandResult.Fail("Du bist doch drin.");
                if (Round.SecondChanceId is not null) return CommandResult.Fail("Gerade legt schon jemand nach.");
                if (Round.PlayedCards.Any(p => p.Effect == JokerEffect.SecondChance))
                    return CommandResult.Fail("Die zweite Chance gibt es einmal pro Runde.");
                Round.SecondChanceId = c.PlayerId;
                Enter(RoundPhase.Verdict, SecondChanceSeconds);
                break;
            }
        }

        if (c.Chaos) g.ChaosUsed = true;
        else player.JokerUsed = true;
        Round.PlayedCards.Add(new PlayedCard(c.PlayerId, cardId, card.Effect, target));
        return CommandResult.Success;
    }

    private CommandResult Admit(Admit c)
    {
        if (Round.Phase != RoundPhase.Verdict) return CommandResult.Fail("Das Urteil kommt nach den Plädoyers.");
        if (c.PlayerId != Round.BouncerId) return CommandResult.Fail("Nur der Türsteher urteilt.");
        var ids = c.GuestIds.Distinct().ToList();
        if (ids.Any(id => Guest(id) is null)) return CommandResult.Fail("Nur Gäste aus der Schlange kommen rein.");
        if (ids.Any(id => Guest(id)!.ByCodeword)) return CommandResult.Fail("Wer das Codewort hatte, ist schon drin.");
        if (ids.Count > AdmitCount) return CommandResult.Fail($"Höchstens {AdmitCount} Gäste reinlassen.");
        if (ids.Count < AdmitCount)
        {
            // Der Bann geht vor (Konzept 6.2): Plätze bleiben nur leer, wenn jeder übrige Gast unter den Bann fällt.
            var rest = Round.Guests.Where(g => !g.ByCodeword && !ids.Contains(g.PlayerId)).Select(g => _roleById[g.RoleId]);
            if (!OrderCheck.MayLeaveEmpty(Order.Ban, rest)) return CommandResult.Fail($"Genau {AdmitCount} Gäste reinlassen.");
        }
        Decide(ids);
        return CommandResult.Success;
    }

    private CommandResult GuessOrder(GuessOrder c)
    {
        if (Round.Phase != RoundPhase.Guess) return CommandResult.Fail("Geraten wird nach dem Urteil.");
        var g = Guest(c.PlayerId);
        if (g is null || g.Admitted) return CommandResult.Fail("Nur abgewiesene Gäste raten.");
        if (g.Guess is not null) return CommandResult.Fail("Schon getippt.");
        if (c.Option < 0 || c.Option >= Round.GuessOptions.Count) return CommandResult.Fail("Diesen Auftrag gibt es nicht.");
        g.Guess = c.Option;
        if (Round.Guests.Where(x => !x.Admitted).All(x => x.Guess is not null)) Timeout();
        return CommandResult.Success;
    }

    private CommandResult VoteGoal(VoteGoal c)
    {
        if (Round.Phase != RoundPhase.Review) return CommandResult.Fail("Ziele werden nach der Enthüllung bestätigt.");
        if (Guest(c.GuestId) is null || c.GuestId == c.PlayerId) return CommandResult.Fail("Über eigene oder fremde Ziele nicht.");
        Round.GoalVotes.RemoveAll(v => v.VoterId == c.PlayerId && v.GuestId == c.GuestId);
        Round.GoalVotes.Add(new GoalVote(c.PlayerId, c.GuestId, c.Fulfilled));
        return CommandResult.Success;
    }

    private CommandResult VoteComplaint(VoteComplaint c)
    {
        if (Round.Phase != RoundPhase.Review) return CommandResult.Fail("Beschwerde gibt es nach der Enthüllung.");
        var g = Guest(c.PlayerId);
        if (g is null || g.Admitted) return CommandResult.Fail("Nur abgewiesene Gäste beschweren sich.");
        if (c.Complain && Player(c.PlayerId).ComplaintUsed) return CommandResult.Fail("Deine Beschwerde für diese Partie ist verbraucht.");
        Round.Complaints[c.PlayerId] = c.Complain;
        return CommandResult.Success;
    }

    private CommandResult VoteFavorite(VoteFavorite c)
    {
        if (Round.Phase != RoundPhase.Review) return CommandResult.Fail("Der Publikumsliebling wird am Ende gewählt.");
        if (Round.ChatVotes) return CommandResult.Fail("Im Streamer-Modus wählt der Chat.");
        if (c.PlayerId == Round.BouncerId) return CommandResult.Fail("Der Türsteher stimmt nicht ab.");
        if (Guest(c.GuestId) is null || c.GuestId == c.PlayerId) return CommandResult.Fail("Wähl einen anderen Gast.");
        Round.FavoriteVotes[c.PlayerId] = c.GuestId;
        return CommandResult.Success;
    }

    private CommandResult ChatTally(ChatFavoriteTally c)
    {
        if (!Round.ChatVotes) return CommandResult.Fail("Der Streamer-Modus ist aus.");
        if (Round.Phase != RoundPhase.Review) return CommandResult.Fail("Der Publikumsliebling wird am Ende gewählt.");
        if (c.Votes.Any(v => Guest(v.Key) is null || v.Value < 0)) return CommandResult.Fail("Unbekannter Gast in der Chat-Wertung.");
        Round.ChatTally = c.Votes.Where(v => v.Value > 0).ToDictionary(v => v.Key, v => v.Value);
        return CommandResult.Success;
    }

    private CommandResult Report(ReportClubRule c)
    {
        if (Round.WarmUp) return CommandResult.Fail("In der ersten Runde gilt die Hausregel noch nicht.");
        if (Round.Phase is not (RoundPhase.LineUp or RoundPhase.Plea or RoundPhase.Verdict))
            return CommandResult.Fail("Gemeldet wird, solange an der Tür geredet wird.");
        bool inRound = c.TargetId == Round.BouncerId || Guest(c.TargetId) is not null;
        if (!inRound || c.TargetId == c.PlayerId) return CommandResult.Fail("Wen meldest du?");
        if (Round.Reports.Any(r => r.ReporterId == c.PlayerId && r.TargetId == c.TargetId))
            return CommandResult.Fail("Schon gemeldet.");
        Round.Reports.Add(new ClubReport(c.PlayerId, c.TargetId));
        return CommandResult.Success;
    }

    // ---------- Ablauf ----------

    private void StartRound(int index)
    {
        State.RoundIndex = index;
        string bouncer = State.Bouncers[index];
        string club = State.Clubs[index];
        var act = NightPlan.ActOf(index, Rounds);
        var guestIds = Shuffled(State.Players.Select(p => p.Id).Where(id => id != bouncer)).ToList();

        // Runde 1 ohne Hausregel (Konzept 3.1, externe Prüfung 11.12.2026): erst die Grundregeln lernen.
        bool warmUp = index == 0 && _settings.WarmUpRound;
        var rolePool = _roles;
        if (club == ZooClubId && !warmUp)
        {
            var animals = _decks.Roles.Where(r => r.HasTag("animal")).ToList();
            if (animals.Count >= guestIds.Count) rolePool = new Deck<RoleCard>(animals, _random);
        }
        var roles = rolePool.DrawDistinct(guestIds.Count);
        var excuses = _excuses.DrawDistinct(2 * guestIds.Count);
        var goals = _goals.DrawDistinct(guestIds.Count);

        // E-20 (30.12.2026): Der Auftrag wird nach den Rollen gewählt und muss an diesem Tisch greifen. Die beiden
        // Aufträge zum Raten kommen aus demselben Vorrat, sonst verriete ein Merkmal, das niemand trägt, die Attrappe.
        IReadOnlyList<BouncerOrderCard> allowed = warmUp ? _decks.BouncerOrders : _decks.OrdersFor(club);
        var applying = allowed.Where(o => OrderCheck.Applies(o, roles)).ToList();
        if (applying.Count >= 3) allowed = applying;
        var fresh = allowed.Where(o => !_usedOrders.Contains(o.Id)).ToList();
        var order = Pick(fresh.Count > 0 ? fresh : allowed);
        _usedOrders.Add(order.Id);
        State.UsedOrders.Add(order.Id);
        var decoys = Shuffled(allowed.Where(o => o.Id != order.Id).Select(o => o.Id)).Take(2);

        State.Round = new RoundState
        {
            Index = index,
            Act = act,
            ClubId = club,
            WarmUp = warmUp,
            BouncerId = bouncer,
            OrderId = order.Id,
            ChatVotes = _settings.StreamerMode,
            Queue = guestIds,
            GuessOptions = Shuffled(decoys.Append(order.Id)).ToList(),
            Guests = guestIds.Select((id, i) => new GuestState
            {
                PlayerId = id,
                RoleId = roles[i].Id,
                ExcuseOptions = new List<string> { excuses[2 * i].Id, excuses[2 * i + 1].Id },
                GoalId = goals[i].Id,
                ChaosId = act == Act.Afterhour ? _jokers.Draw().Id : null,
            }).ToList(),
        };
        // Geheimbund-Keller (5.1): ein Codewort, das nur auf der Rollenkarte eines zufälligen Gastes steht.
        if (!warmUp && _decks.Clubs.FirstOrDefault(c => c.Id == club) is { Codewords.Count: > 0 } cellar && club == ClubIds.SecretCellar)
        {
            State.Round.Codeword = _random.Next(cellar.Codewords.Count);
            State.Round.InitiateId = guestIds[_random.Next(guestIds.Count)];
        }
        Enter(RoundPhase.Draft, PleaTiming.DraftSeconds);
        if (Player(bouncer).Away) AbortRound();
    }

    /// <summary>Nächster anwesender Gast spricht vor; wer „Auf Toilette“ ist, wird übersprungen (3.6).</summary>
    private void NextPlea()
    {
        if (Round.Current >= 0) Guest(CurrentGuestId)!.PleaDone = true;
        Round.Current++;
        while (Round.Current < Round.Queue.Count && Player(Round.Queue[Round.Current]).Away) Round.Current++;
        if (Round.Current < Round.Queue.Count)
        {
            var next = Guest(CurrentGuestId)!;
            Enter(RoundPhase.Plea, PleaTiming.PleaSeconds(State.Players.Count) + (next.SlowMotion ? SlowMotionSeconds : 0));
            next.SlowMotion = false;
        }
        else if (AdmitCount == 0) Decide(Array.Empty<string>());
        else Enter(RoundPhase.Verdict, _settings.VerdictTimeoutSeconds);
    }

    private void Decide(IReadOnlyList<string> admitted)
    {
        foreach (var g in Round.Guests) g.Admitted = g.ByCodeword || admitted.Contains(g.PlayerId);
        Round.SecondChanceId = null;
        var queueRoles = Round.Guests.Select(g => _roleById[g.RoleId]).ToList();
        var admittedRoles = Round.Guests.Where(g => g.Admitted).Select(g => _roleById[g.RoleId]).ToList();
        // Wer per Codewort drin ist, hat der Türsteher nicht ausgesucht: Er bricht keinen Bann (Umsetzungsplan 1.23).
        var byCodeword = Round.Guests.Where(g => g.ByCodeword).Select(g => _roleById[g.RoleId]).ToList();
        Round.OrderOutcome = OrderCheck.Evaluate(Order, queueRoles, admittedRoles, exemptFromBan: byCodeword);
        Enter(RoundPhase.Stamp, PleaTiming.VerdictSeconds);
    }

    private void Finish()
    {
        var spent = State.Players.Where(p => p.ComplaintUsed).Select(p => p.Id).ToList();
        var result = RoundScoring.Score(Round, Order, State.Players.Select(p => p.Id), spent);
        foreach (var p in State.Players) p.Score += result.Points[p.Id];
        // E-04: Eine Ja-Stimme verbraucht die eine Beschwerde des Spielers, ob sie durchgeht oder nicht.
        foreach (var (id, complain) in Round.Complaints)
            if (complain && Round.Guests.Any(x => x.PlayerId == id && !x.Admitted)) Player(id).ComplaintUsed = true;
        State.Results.Add(new Dictionary<string, int>(result.Points));
        foreach (var g in Round.Guests)
            Player(g.PlayerId).Record(new Appearance(g.RoleId, g.ExcuseId, g.Admitted, result.Points[g.PlayerId]));
        Round.Fired = result.Fired;
        if (result.Fired) Player(Round.BouncerId).VestRound = Round.Index + 1;
        NextRound();
    }

    // ---------- Verbindungen (3.6) ----------

    /// <summary>
    /// Verbindung eines Spielers weg oder zurück (Host ruft das auf). Weg: Er bleibt als „Auf Toilette“-Pappaufsteller in
    /// der Schlange, sein Plädoyer wird übersprungen. Ist er Türsteher, wird die Runde ohne Punkte abgebrochen und einmal
    /// am Ende der Nacht nachgeholt (E-14 a, Arbeitsannahme).
    /// </summary>
    /// <summary>Rausgeworfen (3.8): bleibt bis zum Ende der Nacht abwesend und kann nicht Host werden.</summary>
    public void Ban(string playerId)
    {
        if (State.Banned.Contains(playerId)) return;
        State.Banned.Add(playerId);
        var player = State.Players.FirstOrDefault(p => p.Id == playerId);
        if (player is not null && !State.Finished)
        {
            player.Away = true;
            CheckAbsence();
        }
        Touch();
    }

    public void SetAway(string playerId, bool away)
    {
        if (State.Finished) return;
        var player = State.Players.FirstOrDefault(p => p.Id == playerId);
        if (player is null || player.Away == away || (!away && State.Banned.Contains(playerId))) return;
        player.Away = away;
        CheckAbsence();
        Touch();
    }

    /// <summary>Neuer Host nach Host-Migration: rückt in der Nachfolge-Liste nach vorn, der alte Host gilt als weg.</summary>
    public void TakeOver(string newHostId, string oldHostId)
    {
        State.Successors.Remove(newHostId);
        State.Successors.Insert(0, newHostId);
        State.Successors.Remove(oldHostId);
        State.Successors.Add(oldHostId);
        State.Migrations++;
        var old = State.Players.FirstOrDefault(p => p.Id == oldHostId);
        if (old is not null) old.Away = true;
        if (!State.Finished) CheckAbsence();
        Touch();
    }

    private void CheckAbsence()
    {
        if (Player(Round.BouncerId).Away && Round.Phase < RoundPhase.Stamp) AbortRound();
        else if (Round.Phase == RoundPhase.Plea && Player(CurrentGuestId).Away) NextPlea();
    }

    private void AbortRound()
    {
        Round.Aborted = true;
        State.Results.Add(State.Players.ToDictionary(p => p.Id, _ => 0));
        if (!State.Postponed.Contains(Round.BouncerId))
        {
            State.Postponed.Add(Round.BouncerId);
            State.Bouncers.Add(Round.BouncerId);
            State.Clubs.Add(Round.ClubId);
        }
        NextRound();
    }

    private void NextRound()
    {
        if (Round.Index + 1 < Rounds)
        {
            StartRound(Round.Index + 1);
            return;
        }
        Enter(RoundPhase.Done, 0);
        int best = State.Players.Max(p => p.Score);
        State.Vips = State.Players.Where(p => p.Score == best).Select(p => p.Id).ToList();
        State.Finished = true;
    }

    private void Enter(RoundPhase phase, double seconds)
    {
        Round.Phase = phase;
        Round.Remaining = seconds;
    }

    // ---------- Hilfen ----------

    private int AdmitCount => Math.Min(PleaTiming.Admitted(State.Players.Count), Round.Guests.Count(g => !g.ByCodeword));

    /// <summary>Übrige „kommt rein“-Tipps eines Gastes in dieser Runde: so viele, wie es Plätze gibt.</summary>
    private int BetsLeft(string playerId) => PleaTiming.Admitted(State.Players.Count) - Round.Bets.Count(b => b.BettorId == playerId);
    private string CurrentGuestId => Round.Queue[Math.Min(Round.Current, Round.Queue.Count - 1)];
    private bool Waiting(int queueIndex) =>
        queueIndex >= 0 && !(Round.Phase == RoundPhase.Plea && queueIndex <= Round.Current);

    private GuestState? Guest(string playerId) => Round.Guests.FirstOrDefault(g => g.PlayerId == playerId);
    private PlayerState Player(string id) => State.Players.First(p => p.Id == id);

    private void Touch()
    {
        State.Version++;
        Changed?.Invoke(State);
    }

    private CommandResult Do(Action action)
    {
        action();
        return CommandResult.Success;
    }

    private List<string> ClubRotation(int rounds)
    {
        var ids = _settings.ClubIds.Count > 0
            ? _settings.ClubIds.ToList()
            : _decks.Clubs.Where(c => c.Prototype).Select(c => c.Id).ToList();
        if (ids.Count == 0) ids = _decks.Clubs.Select(c => c.Id).ToList();
        foreach (var id in ids.Where(id => _decks.Clubs.All(c => c.Id != id)))
            throw new ArgumentException($"Club {id} unbekannt");
        var order = Shuffled(ids).ToList();
        if (_settings.StartClubId is { } start && order.Remove(start)) order.Insert(0, start);
        return Enumerable.Range(0, rounds).Select(i => order[i % order.Count]).ToList();
    }

    private T Pick<T>(IReadOnlyList<T> list) => list[_random.Next(list.Count)];

    private List<T> Shuffled<T>(IEnumerable<T> items)
    {
        var list = items.ToList();
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = _random.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
        return list;
    }
}
