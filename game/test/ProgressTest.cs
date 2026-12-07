using System.Linq;
using Godot;
using GdUnit4;
using KommstHierNichtRein.Cards;
using KommstHierNichtRein.Core.Progress;
using KommstHierNichtRein.Settings;
using KommstHierNichtRein.UI;
using static GdUnit4.Assertions;

namespace KommstHierNichtRein.Tests;

/// <summary>Karrierelevel, Stempel und Ergebniskarte im Spiel (5.6).</summary>
[TestSuite]
[RequireGodotRuntime]
public class ProgressTest
{
    [TestCase]
    public void Unlocks_AusDatenOrdner_GeladenMitFarben()
    {
        // Ausführen
        var unlocks = CareerStore.Unlocks;
        // Prüfen
        AssertThat(unlocks.Count).IsGreaterEqual(10);
        AssertThat(CareerStore.ColorOf("stamp.laser", Career.DefaultStamp).ToHtml(false)).IsEqual("1ee6ff");
        AssertThat(CareerStore.ColorOf("gibt_es_nicht", Career.DefaultRope).ToHtml(false)).IsEqual("8a1428");
        AssertThat(CareerStore.ColorOf(null, Career.DefaultRope).ToHtml(false)).IsEqual("8a1428");
    }

    [TestCase]
    public void ResultCardView_ZeigtSpitznameRolleUndAusrede()
    {
        // Vorbereiten
        var decks = CardData.Load();
        var role = decks.Roles[0];
        var excuse = decks.Excuses[0];
        var card = new ResultCard("Anna", Nickname.Charmer, role.Id, excuse.Id, 12, 1, 3, 3);
        var view = AutoFree(new ResultCardView(card, new CardTexts(decks)))!;
        // Ausführen
        view._Ready();
        // Prüfen
        var texts = view.FindChildren("*", "Label", true, false).Cast<Label>().Select(l => l.Text).ToList();
        AssertThat(texts).Contains("Anna");
        AssertThat(texts.Any(t => t.Contains(CardTexts.Of(role.Text)))).IsTrue();
        AssertThat(texts.Any(t => t.Contains(CardTexts.Of(excuse.Text)))).IsTrue();
        AssertThat(texts.Count).IsEqual(7);
    }

    [TestCase]
    public void StampOverlay_LaserStempel_DuennerRahmenInStempelfarbe()
    {
        // Vorbereiten
        var overlay = AutoFree(new StampOverlay())!;
        overlay._Ready();
        // Ausführen
        overlay.Slam("REIN", true, "stamp.laser", Color.FromHtml("1ee6ff"));
        // Prüfen
        var style = (StyleBoxFlat)overlay.GetChild<PanelContainer>(0).GetThemeStylebox("panel");
        AssertThat(overlay.StampId).IsEqual("stamp.laser");
        AssertThat(style.BorderWidthTop).IsEqual(3);
        AssertThat(style.BorderColor.ToHtml(false)).IsEqual("1ee6ff");
    }
}
