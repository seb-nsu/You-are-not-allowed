using System.Collections.Generic;
using System.Linq;
using Godot;
using KommstHierNichtRein.Avatars;
using KommstHierNichtRein.Cards;
using KommstHierNichtRein.Core.Clubs;
using KommstHierNichtRein.Core.Match;
using KommstHierNichtRein.Core.Round;
using KommstHierNichtRein.Match;

namespace KommstHierNichtRein.World;

/// <summary>
/// Zeigt den Zustand der Partie auf der Clubstraße: Gäste in Schlangen-Reihenfolge, wer vorspricht, steht im
/// Spotlight; der Türsteher steht neben der Tür; beim Stempel geht die Tür auf und die Eingelassenen gehen rein.
/// Namen, Rollen und Merkmale stehen auf den Schildern aus <see cref="UI.NamePlates"/>.
/// </summary>
public partial class StreetPresenter : Node
{
    private const double Walk = 0.6;
    private readonly ClubStreet _street;
    private readonly LocalMatch _match;
    private readonly Dictionary<string, Avatar> _avatars = new();
    private readonly Dictionary<string, Color> _colors = new();
    private UI.NamePlates _plates = null!;
    private CardTexts _texts => _match.Texts;

    public StreetPresenter(ClubStreet street, LocalMatch match)
    {
        _street = street;
        _match = match;
    }

    public StreetPresenter() : this(null!, null!) { }

    public override void _Ready()
    {
        _street.ClearPlaceholders();
        _plates = new UI.NamePlates(_street.Camera) { Name = "NamePlates" };
        AddChild(_plates);
        foreach (var (p, i) in _match.View.Players.Select((p, i) => (p, i)))
        {
            _colors[p.Id] = PlayerColors.Of(i);
            _avatars[p.Id] = _street.CreateAvatar("Avatar_" + p.Id, _colors[p.Id], 1f);
        }
        _street.FrameQueue(_match.View.Players.Count);
        _match.ViewChanged += Sync;
        Sync();
    }

    private string _lastRoundPhase = "";

    private int _reportCount;
    private string _wordGuest = "";
    private Label3D? _wordCounter;

    /// <summary>
    /// Lip-Sync (1.4): Der Kiefer (<c>jaw_pivot</c>) öffnet sich mit dem Pegel der Stimme. Im Techno-Bunker (1.15) zählt
    /// ein Zähler über dem Türsteher seine Wörter beim aktuellen Gast, grob aus Sprechstößen.
    /// </summary>
    public override void _Process(double delta)
    {
        var voice = Boot.Game.Current?.Voice;
        if (voice is null) return;
        foreach (var (id, avatar) in _avatars)
        {
            avatar.SetVoiceLevel(voice.Level(id));
            HoarsePatch.Show(avatar, voice.Hoarse(id));
        }
        UpdateWordCounter(voice);
    }

    private void UpdateWordCounter(Voice.VoiceChat voice)
    {
        var r = _match.View.Round;
        bool show = r.ClubId == ClubIds.TechnoBunker && r.Phase == RoundPhase.Plea && _avatars.ContainsKey(r.BouncerId);
        if (!show)
        {
            if (_wordCounter is not null) _wordCounter.Visible = false;
            _wordGuest = "";
            return;
        }
        var bursts = voice.Bursts(r.BouncerId);
        string guest = r.Current < r.Queue.Count ? r.Queue[r.Current] : "";
        if (guest != _wordGuest)
        {
            _wordGuest = guest;
            bursts?.Reset();
        }
        if (_wordCounter is null || !IsInstanceValid(_wordCounter) || _wordCounter.GetParent() != _avatars[r.BouncerId])
        {
            _wordCounter?.QueueFree();
            _wordCounter = new Label3D
            {
                Name = "WordCounter", Position = new Vector3(0, 2.35f, 0), Font = UI.Ui.Title, FontSize = 40, OutlineSize = 10,
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, Shaded = false,
            };
            _avatars[r.BouncerId].AddChild(_wordCounter);
        }
        int words = bursts?.Words ?? 0;
        _wordCounter.Visible = true;
        _wordCounter.Text = string.Format(Tr("CLUB_WORDS"), words, ClubIds.TechnoBunkerWordLimit);
        _wordCounter.Modulate = words > ClubIds.TechnoBunkerWordLimit ? new Color(1f, 0.25f, 0.2f) : new Color(1f, 1f, 1f);
    }

    /// <summary>Petz-Knopf (Konzept 7): Tröte und kurz „Gepetzt!“ über dem Gemeldeten.</summary>
    private void Snitched(string targetId)
    {
        Audio.Sfx.Play(this, Audio.Sfx.Horn, volumeDb: -4);
        if (!_avatars.TryGetValue(targetId, out var avatar)) return;
        var label = new Label3D
        {
            Text = Tr("CLUB_SNITCHED"), Position = new Vector3(0, 2.9f, 0), Font = UI.Ui.Title, FontSize = 52, OutlineSize = 12,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, Shaded = false, Modulate = new Color(1f, 0.8f, 0.2f),
        };
        avatar.AddChild(label);
        var tween = label.CreateTween();
        tween.TweenProperty(label, "position:y", 3.4f, 1.2f);
        tween.Parallel().TweenProperty(label, "modulate:a", 0f, 1.2f).SetDelay(0.5f);
        tween.TweenCallback(Callable.From(label.QueueFree));
    }

    private static Node3D MegaphoneProp()
    {
        var cone = new CsgCylinder3D
        {
            Name = "Megaphone", Radius = 0.16f, Height = 0.45f, Cone = true, Sides = 10,
            Position = new Vector3(0.35f, 1.35f, 0.25f), RotationDegrees = new Vector3(0, 0, 90),
            Material = Greybox.Neon(new Color(1f, 0.85f, 0.1f)),
        };
        return cone;
    }

    /// <summary>Kurzer Kamera-Stoß, wenn der Stempel knallt.</summary>
    private void Shake()
    {
        var cam = _street.Camera;
        var tween = CreateTween();
        foreach (var x in new[] { 0.12f, -0.1f, 0.06f, -0.03f, 0f })
            tween.TweenProperty(cam, "h_offset", x, 0.04f);
    }

    /// <summary>Siegerehrung: Alle in normaler Größe auf ihrem Platz, der VIP trägt die Krone, die ersten drei jubeln.</summary>
    private Vector3 Award(Avatar avatar, PlayerState player, MatchState v)
    {
        int place = v.Players.OrderByDescending(p => p.Score).ToList().IndexOf(player);
        avatar.Scale = Vector3.One;
        avatar.Bouncer = false;
        // Wer zuletzt an der Tür stand, hat keine Rolle: Dann zählt die beste der Nacht.
        string? roleId = v.Round.Guests.FirstOrDefault(g => g.PlayerId == player.Id)?.RoleId ?? player.Best?.RoleId;
        avatar.SetRole(_match.Decks.Roles.FirstOrDefault(c => c.Id == roleId), v.Players.IndexOf(player));
        if (v.Vips.Contains(player.Id)) avatar.SetHat("crown");
        avatar.Mood = place < 3 || v.Vips.Contains(player.Id) ? Mood.Cheer : Mood.None;
        return ClubStreet.PodiumSpot(place);
    }

    private void Sync()
    {
        var v = _match.View;
        var r = v.Round;
        _street.ApplyClub(r.ClubId, _texts.ClubName(r.ClubId).ToUpperInvariant());
        _street.SetRope(Settings.CareerStore.ColorOf(v.Rope, Core.Progress.Career.DefaultRope));
        if (r.Reports.Count < _reportCount) _reportCount = 0;
        for (; _reportCount < r.Reports.Count; _reportCount++) Snitched(r.Reports[_reportCount].TargetId);

        foreach (var p in v.Players)
        {
            var avatar = _avatars[p.Id];
            bool bouncer = p.Id == r.BouncerId;
            avatar.Scale = Vector3.One * (bouncer ? 2f : 1f);
            avatar.Bouncer = bouncer;
            var guest = r.Guests.FirstOrDefault(g => g.PlayerId == p.Id);
            avatar.SetRole(bouncer || guest is null ? null : _match.Decks.Roles.FirstOrDefault(c => c.Id == guest.RoleId), v.Players.IndexOf(p));
            avatar.Mood = bouncer || guest is null || r.Phase < RoundPhase.Stamp ? Mood.None : guest.Admitted ? Mood.Cheer : Mood.Sad;
            Vector3 target;
            bool visible = true;
            if (v.Finished) target = Award(avatar, p, v);
            else if (bouncer) target = _street.BouncerSpot.Position;
            else
            {
                int index = r.Queue.IndexOf(p.Id);
                int slot = r.Phase == RoundPhase.Plea ? index - r.Current : index + 1;
                if (r.Phase > RoundPhase.Plea) slot = index + 1;
                // Geheimbund-Keller: Mit Codewort geht es sofort durch die Tür, noch vor dem Urteil.
                if (guest is { ByCodeword: true } && r.Phase < RoundPhase.Stamp) target = new Vector3(0, 0, -1.5f);
                else if (r.Phase >= RoundPhase.Stamp && guest is { Admitted: true })
                {
                    target = new Vector3(0, 0, -1.5f);
                    visible = r.Phase == RoundPhase.Stamp;
                }
                else if (slot <= 0) target = slot == 0 ? _street.Spotlight.Position : new Vector3(-3f - index, 0, 2.6f);
                else target = _street.QueueSpots[System.Math.Min(slot, _street.QueueSpots.Count - 1)].Position + new Vector3(slot >= _street.QueueSpots.Count ? slot - _street.QueueSpots.Count + 1 : 0, 0, 0);
            }
            avatar.Visible = visible;
            // Wer schon geredet hat, steht links zusammen; dort würden sich die Schilder nur überdecken.
            bool done = !bouncer && r.Phase == RoundPhase.Plea && r.Queue.IndexOf(p.Id) < r.Current;
            // In der Urteilsfahrt liegen bei acht Gästen die Namensschilder übereinander (ChatGPT-Prüfung): kurz ausblenden.
            // Am Ende gehört die Bühne der Ergebniskarte.
            _plates.Set(p.Id, avatar, new UI.NamePlates.Info(p.Name, _colors[p.Id], bouncer || guest is null ? "" : _texts.Role(guest.RoleId),
                bouncer || guest is null ? System.Array.Empty<string>() : _texts.Card<Core.Cards.RoleCard>(guest.RoleId).Tags,
                p.Away ? Tr("AWAY_TOILET") : "", r.Phase is not (RoundPhase.Stamp or RoundPhase.Review) && !v.Finished && !done));
            if (avatar.Position.DistanceTo(target) > 0.01f)
                avatar.CreateTween().TweenProperty(avatar, "position", target, Walk).SetTrans(Tween.TransitionType.Sine);
        }

        if (v.Finished) _street.Ceremony();
        string key = $"{r.Index}/{r.Phase}";
        if (key == _lastRoundPhase) return;
        _lastRoundPhase = key;
        _street.Door.SetOpen(r.Phase == RoundPhase.Stamp || v.Finished);
        if (r.Phase == RoundPhase.Stamp)
        {
            Shake();
            _street.Verdict(r.Guests.Any(g => g.Admitted));
        }

        // Megafon in der Peak-Time (1.16): Trichter am Türsteher
        foreach (var (id, avatar) in _avatars)
        {
            bool has = id == r.BouncerId && r.Act == Act.PeakTime;
            var cone = avatar.GetNodeOrNull<Node3D>("Megaphone");
            if (has && cone is null) avatar.AddChild(MegaphoneProp());
            else if (!has && cone is not null) cone.QueueFree();
        }
    }
}
