using System;
using KommstHierNichtRein.Core.Diagnostics;
using Xunit;

namespace KommstHierNichtRein.Core.Tests;

public class ConnectionLogTests
{
    private TimeSpan _now;

    private ConnectionLog Log() => new(() => _now);

    [Fact]
    public void Export_ErsetztIdsDurchPseudonyme()
    {
        var log = Log();
        log.SetMe("76561198000000001");
        log.Add(ConnectionEvent.PeerJoined, "76561198000000002");
        _now = TimeSpan.FromSeconds(12.3);
        log.Add(ConnectionEvent.SessionFailed, "76561198000000002", "Sitzung mit 76561198000000002 getrennt (Timeout)");
        log.Add(ConnectionEvent.PeerJoined, "76561198000000003");

        string text = log.Export(new[] { "Ich bin 76561198000000001" });
        Assert.DoesNotContain("7656119800000000", text);
        Assert.Contains("Ich bin Ich", text);
        Assert.Contains("00:00:12.3  SessionFailed  P1    Sitzung mit P1 getrennt (Timeout)", text);
        Assert.Contains("P2", text);
        Assert.Contains("PeerJoined 2", text);
    }

    [Fact]
    public void Kapazitaet_VerwirftAeltesteEintraege()
    {
        var log = Log();
        for (int i = 0; i < ConnectionLog.Capacity + 5; i++) log.Add(ConnectionEvent.Quality, "a", $"ping {i}");
        Assert.Equal(ConnectionLog.Capacity, log.Entries.Count);
        Assert.Equal(ConnectionLog.Capacity + 5, log.Count(ConnectionEvent.Quality));
        string text = log.Export();
        Assert.Contains("ältere 5 Einträge verworfen", text);
        Assert.DoesNotContain("ping 4\n", text.Replace("\r", ""));
    }
}
