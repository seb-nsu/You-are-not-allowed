using System.Collections.Generic;
using System.Linq;
using KommstHierNichtRein.Core.Cards;

namespace KommstHierNichtRein.Core.Clubs;

/// <summary>
/// Ein Club mit genau einer Sonderregel (Konzept 7). <see cref="ExcludedOrderTags"/> sind Auftrags-Tags, die in diesem
/// Club nicht gezogen werden (z. B. <c>address_du</c> im Seniorentanztee). <see cref="Prototype"/> markiert die Clubs
/// des digitalen Prototyps (Umsetzungsplan 1.15).
/// </summary>
public sealed record Club(
    string Id,
    LocalizedText Name,
    LocalizedText Rule,
    IReadOnlyList<string> ExcludedOrderTags,
    bool Prototype)
{
    public bool Allows(BouncerOrderCard order)
    {
        foreach (var tag in order.Tags)
        {
            if (ExcludedOrderTags.Contains(tag)) return false;
        }
        return true;
    }
}

/// <summary>Ids der Clubs, die im Spiel eigene Technik haben (Konzept 7, Umsetzungsplan 1.15).</summary>
public static class ClubIds
{
    /// <summary>Wortzähler über dem Türsteher.</summary>
    public const string TechnoBunker = "club.techno_bunker";
    /// <summary>Siezen-Pflicht; Petz-Knopf mit Tröte.</summary>
    public const string SeniorTeaDance = "club.senior_tea_dance";
    /// <summary>Funkfilter auf allen Mikros, Rausch-Squelch am Ende jeder Sprechphase.</summary>
    public const string SpaceLounge = "club.space_lounge";
    /// <summary>Höchstens so viele Wörter pro Gast im Techno-Bunker.</summary>
    public const int TechnoBunkerWordLimit = 3;
}
