using System;
using System.Collections.Generic;
using System.Text;
using Godot;
using KommstHierNichtRein.Core.Streaming;

namespace KommstHierNichtRein.Streaming;

/// <summary>
/// Liest den Twitch-Chat eines Kanals (5.4, Konzept 13.6): TLS-Verbindung zu <see cref="TwitchIrc.Host"/>, anonym und
/// nur lesend, ohne eigenen Server. Bricht die Verbindung ab, versucht der Client es nach 2, 4, 8 … bis 60 s wieder.
/// </summary>
public partial class TwitchChatClient : Node
{
    public enum State { Connecting, Connected, Waiting }

    private readonly string _channel;
    private StreamPeerTcp? _tcp;
    private StreamPeerTls? _tls;
    private readonly StringBuilder _buffer = new();
    private bool _sentHandshake;
    private double _retryIn;
    private double _backoff = 2;

    public TwitchChatClient(string channel) => _channel = channel;
    public TwitchChatClient() : this("") { }

    public State Status { get; private set; } = State.Waiting;
    public string Channel => _channel;

    /// <summary>Neue Chatzeile.</summary>
    public event Action<ChatLine>? Message;

    public override void _Ready() => Connect();

    private void Connect()
    {
        Close();
        _tcp = new StreamPeerTcp();
        if (_tcp.ConnectToHost(TwitchIrc.Host, TwitchIrc.Port) != Error.Ok)
        {
            Retry("Verbindung nicht möglich");
            return;
        }
        Status = State.Connecting;
        _sentHandshake = false;
    }

    public override void _Process(double delta)
    {
        if (Status == State.Waiting)
        {
            _retryIn -= delta;
            if (_retryIn <= 0 && _channel.Length > 0) Connect();
            return;
        }
        if (_tls is null)
        {
            _tcp!.Poll();
            var tcp = _tcp.GetStatus();
            if (tcp == StreamPeerTcp.Status.Error || tcp == StreamPeerTcp.Status.None) { Retry("TCP getrennt"); return; }
            if (tcp != StreamPeerTcp.Status.Connected) return;
            _tls = new StreamPeerTls();
            if (_tls.ConnectToStream(_tcp, TwitchIrc.Host) != Error.Ok) { Retry("TLS fehlgeschlagen"); return; }
        }
        _tls.Poll();
        var status = _tls.GetStatus();
        if (status == StreamPeerTls.Status.Handshaking) return;
        if (status != StreamPeerTls.Status.Connected) { Retry("TLS getrennt"); return; }
        if (!_sentHandshake)
        {
            foreach (var line in TwitchIrc.Handshake(_channel, (int)(Time.GetTicksMsec() % int.MaxValue))) SendLine(line);
            _sentHandshake = true;
            Status = State.Connected;
            _backoff = 2;
            GD.Print($"TWITCH verbunden mit #{_channel}");
        }
        int available = _tls.GetAvailableBytes();
        if (available <= 0) return;
        var data = _tls.GetPartialData(available);
        if ((Error)(int)data[0] != Error.Ok) { Retry("Lesen fehlgeschlagen"); return; }
        _buffer.Append(Encoding.UTF8.GetString(data[1].AsByteArray()));
        foreach (var line in TakeLines()) Handle(line);
    }

    private IEnumerable<string> TakeLines()
    {
        var text = _buffer.ToString();
        int end = text.LastIndexOf('\n');
        if (end < 0) yield break;
        _buffer.Clear();
        _buffer.Append(text[(end + 1)..]);
        foreach (var line in text[..end].Split('\n')) if (line.Length > 0) yield return line.TrimEnd('\r');
    }

    private void Handle(string line)
    {
        if (TwitchIrc.Reply(line) is { } reply) { SendLine(reply); return; }
        if (TwitchIrc.Parse(line) is { } chat) Message?.Invoke(chat);
    }

    private void SendLine(string line) => _tls?.PutData(Encoding.UTF8.GetBytes(line + "\r\n"));

    private void Retry(string reason)
    {
        GD.PushWarning($"Twitch-Chat #{_channel}: {reason}, neuer Versuch in {_backoff:0} s");
        Close();
        Status = State.Waiting;
        _retryIn = _backoff;
        _backoff = Math.Min(60, _backoff * 2);
    }

    private void Close()
    {
        _tls?.DisconnectFromStream();
        _tcp?.DisconnectFromHost();
        _tls = null;
        _tcp = null;
        _buffer.Clear();
    }

    public override void _ExitTree() => Close();
}
