using System.Collections.Generic;
using System.Linq;
using KommstHierNichtRein.Core.Match;

namespace KommstHierNichtRein.Core.Progress;

/// <summary>Spitzname auf der Ergebniskarte, aus dem Verlauf der Nacht.</summary>
public enum Nickname
{
    /// <summary>VIP der Nacht.</summary>
    Vip,
    /// <summary>Bei jedem Auftritt reingekommen (mindestens zwei).</summary>
    Charmer,
    /// <summary>Nie reingekommen.</summary>
    Doorstop,
    /// <summary>Mindestens die Hälfte der Auftritte drin.</summary>
    Regular,
    /// <summary>Alles andere.</summary>
    NightOwl,
}

/// <summary>
/// Inhalt der Ergebniskarte am Partie-Ende (Umsetzungsplan 5.6, Konzept 10): Spitzname, Rolle und beste Ausrede.
/// Der beste Auftritt ist der mit den meisten Punkten; bei Gleichstand zählt „reingekommen“, dann der spätere.
/// </summary>
public sealed record ResultCard(
    string PlayerName,
    Nickname Nickname,
    string? RoleId,
    string? ExcuseId,
    int Score,
    int Rank,
    int Admitted,
    int Appearances)
{
    public static ResultCard? For(MatchState state, string playerId)
    {
        var me = state.Players.FirstOrDefault(p => p.Id == playerId);
        if (me is null) return null;
        var best = me.Best;
        int rank = 1 + state.Players.Count(p => p.Score > me.Score);
        return new ResultCard(me.Name, NicknameFor(state.Vips.Contains(playerId), me.Admitted, me.Appearances), best?.RoleId, best?.ExcuseId,
            me.Score, rank, me.Admitted, me.Appearances);
    }

    public static Nickname NicknameFor(bool vip, int admitted, int appearances) =>
        vip ? Nickname.Vip
        : appearances >= 2 && admitted == appearances ? Nickname.Charmer
        : appearances > 0 && admitted == 0 ? Nickname.Doorstop
        : appearances > 0 && admitted * 2 >= appearances ? Nickname.Regular
        : Nickname.NightOwl;

    /// <summary>Textschlüssel des Spitznamens in <c>game/locale/texts.csv</c>.</summary>
    public string NicknameKey => "NICK_" + Nickname.ToString().ToUpperInvariant();

    /// <summary>Dateiname ohne Pfad: <c>ergebniskarte_&lt;name&gt;_&lt;stempel&gt;.png</c>, nur sichere Zeichen.</summary>
    public string FileName(string stamp)
    {
        var name = new string(PlayerName.Select(c => char.IsLetterOrDigit(c) ? char.ToLowerInvariant(c) : '_').ToArray()).Trim('_');
        if (name.Length == 0) name = "spieler";
        if (name.Length > 24) name = name[..24];
        return $"ergebniskarte_{name}_{stamp}.png";
    }
}

/// <summary>Hilfe für Listen von Karten.</summary>
public static class ResultCards
{
    public static IReadOnlyList<ResultCard> All(MatchState state) =>
        state.Players.Select(p => ResultCard.For(state, p.Id)!).OrderBy(c => c.Rank).ToList();
}
