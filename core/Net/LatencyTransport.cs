using System;
using System.Collections.Generic;

namespace KommstHierNichtRein.Core.Net;

/// <summary>
/// Legt künstliche Verzögerung, Schwankung und Verlust auf einen anderen Transport, um schlechte Leitungen zu testen.
/// Kopie des Bausteins aus der Spiele-Basis (<c>bausteine/dotnet/core/Net/LatencyTransport.cs</c>, Stand 29.12.2026).
/// Wirkt beim Empfang: Alles von einem Absender bleibt in Reihenfolge, zuverlässige Pakete gehen nie verloren.
/// Anders als im Baustein warten hier auch Beitritt und Abgang in derselben Schlange. Sonst käme ein Paket von vor dem
/// Abbruch erst nach dem Wiedereintritt an, was über ENet und Steam nicht vorkommt.
/// </summary>
public sealed class LatencyTransport : INetTransport
{
    private readonly INetTransport _inner;
    private readonly Func<double> _nowMs;
    private readonly double _delayMs, _jitterMs, _lossPercent;
    private readonly Random _rng;
    private readonly List<(double Due, long Order, string Peer, Action Fire)> _waiting = new();
    private readonly Dictionary<string, double> _lastDue = new();
    private long _order;
    private bool _disposed;

    /// <param name="inner">Eigentlicher Transport.</param>
    /// <param name="nowMs">Uhr in Millisekunden.</param>
    /// <param name="delayMs">Verzögerung je Richtung.</param>
    /// <param name="jitterMs">Schwankung, plus oder minus.</param>
    /// <param name="lossPercent">Verlust in Prozent, beim Senden und nur für <see cref="Channel.Unreliable"/>.</param>
    public LatencyTransport(INetTransport inner, Func<double> nowMs, double delayMs, double jitterMs = 0, double lossPercent = 0, int seed = 1)
    {
        (_inner, _nowMs, _delayMs, _jitterMs, _lossPercent, _rng) = (inner, nowMs, delayMs, jitterMs, lossPercent, new Random(seed));
        inner.PeerJoined += id => Later(id, () => PeerJoined?.Invoke(id));
        inner.PeerLeft += id => Later(id, () => PeerLeft?.Invoke(id));
        inner.Received += (id, data) => Later(id, () => Received?.Invoke(id, data));
    }

    public string LocalPeerId => _inner.LocalPeerId;
    public IReadOnlyCollection<string> Peers => _inner.Peers;
    /// <summary>Was noch unterwegs ist.</summary>
    public int Pending => _waiting.Count;

    public event Action<string>? PeerJoined;
    public event Action<string>? PeerLeft;
    public event Action<string, byte[]>? Received;

    public void Send(string peerId, byte[] data, Channel channel = Channel.Reliable)
    {
        if (channel == Channel.Unreliable && _rng.NextDouble() * 100 < _lossPercent) return;
        _inner.Send(peerId, data, channel);
    }

    private void Later(string peer, Action fire)
    {
        double due = _nowMs() + Math.Max(0, _delayMs + (_rng.NextDouble() * 2 - 1) * _jitterMs);
        if (_lastDue.TryGetValue(peer, out double last) && due < last) due = last;
        _lastDue[peer] = due;
        _waiting.Add((due, _order++, peer, fire));
    }

    public void Poll()
    {
        _inner.Poll();
        double now = _nowMs();
        var ready = _waiting.FindAll(w => w.Due <= now);
        if (ready.Count == 0) return;
        _waiting.RemoveAll(w => w.Due <= now);
        ready.Sort((a, b) => a.Due != b.Due ? a.Due.CompareTo(b.Due) : a.Order.CompareTo(b.Order));
        foreach (var w in ready)
        {
            // Ein Ereignis kann den Transport schließen (Rauswurf); danach kommt nichts mehr an.
            if (_disposed) return;
            w.Fire();
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _waiting.Clear();
        _inner.Dispose();
    }
}
