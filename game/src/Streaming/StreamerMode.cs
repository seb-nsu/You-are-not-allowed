using System.Collections.Generic;
using System.Linq;
using Godot;
using KommstHierNichtRein.Core.Match;
using KommstHierNichtRein.Core.Round;
using KommstHierNichtRein.Core.Streaming;
using KommstHierNichtRein.Match;

namespace KommstHierNichtRein.Streaming;

/// <summary>
/// Streamer-Modus beim Host (5.4): Während der Review zählt der Twitch-Chat <c>!1</c> bis <c>!7</c> für den
/// Publikumsliebling. Der Zwischenstand geht höchstens zweimal pro Sekunde als <see cref="ChatFavoriteTally"/> an die
/// Partie, damit alle ihn sehen. Chatzeilen kommen vom <see cref="TwitchChatClient"/> oder in Tests über <see cref="Add"/>.
/// </summary>
public partial class StreamerMode : Node
{
    public const double SendEverySeconds = 0.5;

    private readonly LocalMatch _match;
    private readonly ChatFavoriteVote _vote = new();
    private string _roundKey = "";
    private bool _dirty;
    private double _sinceSend = SendEverySeconds;

    public StreamerMode(LocalMatch match, TwitchChatClient? chat)
    {
        _match = match;
        Chat = chat;
    }

    public StreamerMode() : this(null!, null) { }

    public TwitchChatClient? Chat { get; }
    public bool VoteOpen => _vote.Open;
    public IReadOnlyDictionary<string, int> Tally => _vote.Tally();

    public override void _Ready()
    {
        if (Chat is not null)
        {
            Chat.Message += Add;
            AddChild(Chat);
        }
        _match.ViewChanged += OnView;
    }

    /// <summary>Eine Chatzeile werten.</summary>
    public void Add(ChatLine line)
    {
        if (_vote.Add(line)) _dirty = true;
    }

    private void OnView()
    {
        if (!_match.IsHost || !_match.Started) return;
        var r = _match.View.Round;
        bool review = r.ChatVotes && r.Phase == RoundPhase.Review;
        string key = $"{_match.View.Night}/{r.Index}";
        if (review && (!_vote.Open || key != _roundKey))
        {
            _roundKey = key;
            _vote.Start(r.Queue.ToList());
            _dirty = false;
        }
        else if (!review && _vote.Open) _vote.Stop();
    }

    public override void _Process(double delta)
    {
        _sinceSend += delta;
        if (!_dirty || !_vote.Open || _sinceSend < SendEverySeconds) return;
        _sinceSend = 0;
        _dirty = false;
        _match.Send(new ChatFavoriteTally(_vote.Tally().ToDictionary(t => t.Key, t => t.Value)));
    }
}
