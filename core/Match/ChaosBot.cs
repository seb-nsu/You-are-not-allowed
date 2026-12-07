using System;
using System.Collections.Generic;
using System.Linq;

namespace KommstHierNichtRein.Core.Match;

/// <summary>
/// Chaos-Bot (Umsetzungsplan 1.18): schickt zufällige, oft unpassende Befehle mit zufälligen Zielen, auch in der
/// falschen Phase oder für fremde Spieler. Der Host muss alles sauber ablehnen oder ausführen, ohne dass die Partie
/// hängen bleibt oder Clients auseinanderlaufen. Fortschritt bringen nebenher <see cref="SimpleBot"/> und die Timer.
/// </summary>
public static class ChaosBot
{
    public static GameCommand Next(Random rng, string me, MatchState view)
    {
        var ids = view.Players.Select(p => p.Id).Append("niemand").Append(me).ToList();
        string Any() => ids[rng.Next(ids.Count)];
        int N() => rng.Next(-1, 4);
        GameCommand command = rng.Next(12) switch
        {
            0 => new ChooseExcuse(N()),
            1 => new EndPlea(),
            2 => new PlaceBet(rng.Next(2) == 0),
            3 => new PlayCard(rng.Next(2) == 0, rng.Next(3) == 0 ? null : Any()),
            4 => new Admit(Enumerable.Range(0, rng.Next(4)).Select(_ => Any()).ToList()),
            5 => new GuessOrder(N()),
            6 => new VoteGoal(Any(), rng.Next(2) == 0),
            7 => new VoteComplaint(rng.Next(2) == 0),
            8 => new VoteFavorite(Any()),
            9 => new ReportClubRule(Any()),
            10 => new ConfirmCodeword(),
            _ => new Advance(),
        };
        return command with { PlayerId = me };
    }

    /// <summary>Zufällige Bytes, wie sie ein kaputter oder böswilliger Client schicken könnte.</summary>
    public static byte[] Garbage(Random rng)
    {
        var data = new byte[rng.Next(0, 64)];
        rng.NextBytes(data);
        if (data.Length > 2 && rng.Next(2) == 0) data[0] = (byte)'{';
        return data;
    }
}
