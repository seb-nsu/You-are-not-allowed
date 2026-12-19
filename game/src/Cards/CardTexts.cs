using System.Collections.Generic;
using System.Linq;
using Godot;
using KommstHierNichtRein.Core.Cards;
using KommstHierNichtRein.Core.Clubs;

namespace KommstHierNichtRein.Cards;

/// <summary>Kartentexte nach ID in der aktuellen Sprache (Deutsch, sonst Englisch).</summary>
public sealed class CardTexts
{
    private readonly Dictionary<string, Card> _cards;
    private readonly Dictionary<string, Club> _clubs;

    public CardTexts(DeckSet decks)
    {
        _cards = decks.AllCards().ToDictionary(c => c.Id);
        _clubs = decks.Clubs.ToDictionary(c => c.Id);
    }

    public static Language Language => TranslationServer.GetLocale().StartsWith("de") ? Language.De : Language.En;

    public static string Of(LocalizedText text) => text.Get(Language);

    public T Card<T>(string id) where T : Card => (T)_cards[id];

    public string Role(string id) => Of(Card<RoleCard>(id).Text);

    /// <summary>
    /// Merkmalzeile einer Rolle („Senior · Hut“): Danach urteilen die Tag-Regeln der Aufträge, deshalb muss sie jeder
    /// sehen können (ChatGPT-Prüfung 18.12.2026, F197/F176). Text aus <c>TAG_*</c> in texts.csv.
    /// </summary>
    public string RoleTraits(string id) =>
        string.Join(" · ", Card<RoleCard>(id).Tags.Select(t => TranslationServer.Translate("TAG_" + t.ToUpperInvariant()).ToString()));

    /// <summary>Rollentext mit Merkmalzeile in Klammern, falls die Rolle Merkmale hat.</summary>
    public string RoleWithTraits(string id)
    {
        string traits = RoleTraits(id);
        return traits.Length == 0 ? Role(id) : $"{Role(id)} [{traits}]";
    }
    public string Excuse(string id) => Of(Card<ExcuseCard>(id).Text);
    public IEnumerable<string> Cues(string id) => Card<ExcuseCard>(id).Emergency.Select(Of);
    public string Goal(string id) => Of(Card<SecretGoalCard>(id).Text);
    public string JokerTitle(string id) => Of(Card<JokerCard>(id).Title);
    public string JokerText(string id) => Of(Card<JokerCard>(id).Text);
    public JokerEffect JokerEffect(string id) => Card<JokerCard>(id).Effect;
    public string Ban(string id) => Of(Card<BouncerOrderCard>(id).Ban.Text);
    public string Duty(string id) => Of(Card<BouncerOrderCard>(id).Duty.Text);
    public string ClubName(string id) => Of(_clubs[id].Name);
    public string ClubRule(string id) => Of(_clubs[id].Rule);
    public string Codeword(string clubId, int index) =>
        _clubs.TryGetValue(clubId, out var club) && index >= 0 && index < club.Codewords.Count ? Of(club.Codewords[index]) : "?";
}
