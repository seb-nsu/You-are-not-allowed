using System.Linq;
using Godot;
using GdUnit4;
using KommstHierNichtRein.Cards;
using KommstHierNichtRein.Core.Workshop;
using KommstHierNichtRein.Match;
using KommstHierNichtRein.UI;
using static GdUnit4.Assertions;

namespace KommstHierNichtRein.Tests;

/// <summary>Deck-Editor und eigene Kartenpakete in der Partie (5.3).</summary>
[TestSuite]
[RequireGodotRuntime]
public class DeckEditorTest
{
    private static DeckEditor NewEditor()
    {
        var editor = AutoFree(new DeckEditor(CardData.Load().Tags.RoleTags))!;
        editor._Ready();
        editor.New();
        return editor;
    }

    private static T Field<T>(Node root, string action) where T : Node =>
        (T)root.FindChildren("*", typeof(T).Name, true, false).First(n => n.HasMeta("action") && n.GetMeta("action").AsString() == action);

    [TestCase]
    public void Add_RolleMitTag_LandetImPaket()
    {
        // Vorbereiten
        var editor = NewEditor();
        Field<LineEdit>(editor, "card_de").Text = "Weihnachtsmann im Urlaub";
        Field<LineEdit>(editor, "card_en").Text = "Santa on vacation";
        Field<CheckBox>(editor, "tag_hat").ButtonPressed = true;
        // Ausführen
        editor.Add();
        // Prüfen
        AssertThat(editor.Pack!.Roles.Count).IsEqual(1);
        AssertThat(editor.Pack.Roles[0].Id).IsEqual("role.santa_on_vacation");
        AssertThat(editor.Pack.Roles[0].Tags).ContainsExactly("hat");
        AssertThat(Field<LineEdit>(editor, "card_de").Text).IsEmpty();
    }

    [TestCase]
    public void Add_AusredeOhneStichworte_Abgelehnt()
    {
        // Vorbereiten
        var editor = NewEditor();
        var kind = Field<OptionButton>(editor, "card_kind");
        kind.Select(1);
        kind.EmitSignal(OptionButton.SignalName.ItemSelected, 1);
        Field<LineEdit>(editor, "card_de").Text = "Ich bin der Weihnachtsmann.";
        Field<LineEdit>(editor, "card_en").Text = "I am Santa.";
        // Ausführen
        editor.Add();
        // Prüfen
        AssertThat(editor.Pack!.Excuses.Count).IsEqual(0);
        AssertThat(editor.Status).IsEqual(editor.Tr("EDITOR_NEED_CUES"));
    }

    [TestCase]
    public void Save_LeeresPaket_ZeigtFehlerStattZuSpeichern()
    {
        // Vorbereiten
        var editor = NewEditor();
        // Ausführen
        bool saved = editor.Save();
        // Prüfen
        AssertThat(saved).IsFalse();
        AssertThat(editor.Status).Contains("keine Karten");
    }

    [TestCase]
    public void LocalMatch_MitPaket_KartenSindImDeckUndTexteDa()
    {
        // Vorbereiten
        var pack = PackDraft.Create("Test", "Claude", 1);
        for (int i = 0; i < 3; i++) pack.AddRole($"Testrolle {i}", $"Test role {i}", new[] { "food" }, true);
        var match = AutoFree(new LocalMatch(3, 1) { Packs = new[] { pack.ToJson(false), "{kaputt" } })!;
        // Ausführen
        match._Ready();
        // Prüfen
        var mine = match.Decks.Roles.Where(r => r.Id.StartsWith("role.ws_test_00001_")).ToList();
        AssertThat(mine.Count).IsEqual(3);
        AssertThat(match.PackErrors.Count).IsEqual(1);
        AssertThat(match.Texts.Role(mine[0].Id)).IsNotEmpty();
        AssertThat(match.Started).IsTrue();
    }
}
