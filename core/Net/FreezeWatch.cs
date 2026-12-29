using System.Collections.Generic;
using KommstHierNichtRein.Core.Match;

namespace KommstHierNichtRein.Core.Net;

/// <summary>
/// Findet Gäste, die verbunden sind, aber keinen neuen Stand mehr annehmen. Der Sicht-Vergleich überspringt Gäste mit
/// altem Stand, weil Pakete unterwegs sein dürfen; ohne diese Prüfung fiele ein eingefrorener Gast erst am Zeitlimit auf.
/// Idee des Falls: <c>client_frozen</c> aus coop-anything, <c>tools/bots/coopbots/fakecoop.py</c> (MIT, Commit 0d47b39), neu geschrieben.
/// </summary>
public sealed class FreezeWatch
{
    private readonly double _limitSeconds;
    private readonly Dictionary<string, (int Night, int Version, double Since)> _last = new();

    /// <param name="limitSeconds">So lange darf ein Gast hinterherhinken, ohne dass sich sein Stand bewegt.</param>
    public FreezeWatch(double limitSeconds) => _limitSeconds = limitSeconds;

    /// <summary>Gast ist weg oder gerade neu verbunden: Uhr zurücksetzen.</summary>
    public void Forget(string clientId) => _last.Remove(clientId);

    /// <summary>Gibt eine Meldung zurück, wenn der Gast hinter dem Host liegt und seit dem Zeitlimit stillsteht.</summary>
    public string? Check(string clientId, MatchState? seen, MatchState host, double nowSeconds)
    {
        int night = seen?.Night ?? -1, version = seen?.Version ?? -1;
        bool current = night == host.Night && version == host.Version;
        if (current || !_last.TryGetValue(clientId, out var last) || last.Night != night || last.Version != version)
        {
            _last[clientId] = (night, version, nowSeconds);
            return null;
        }
        double still = nowSeconds - last.Since;
        return still <= _limitSeconds ? null
            : $"{clientId} eingefroren: seit {still:0.0} s bei Nacht {night}, Version {version}, Host bei Nacht {host.Night}, Version {host.Version}";
    }
}
