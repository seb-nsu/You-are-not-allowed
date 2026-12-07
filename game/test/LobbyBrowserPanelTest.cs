using System.Collections.Generic;
using Godot;
using GdUnit4;
using KommstHierNichtRein.Core.Net;
using KommstHierNichtRein.UI;
using static GdUnit4.Assertions;

namespace KommstHierNichtRein.Tests;

/// <summary>Lobby-Liste der öffentlichen Lobbys (5.5): Filter, Zeilen, Beitreten und Hosten.</summary>
[TestSuite]
[RequireGodotRuntime]
public class LobbyBrowserPanelTest
{
    private readonly List<LobbyFilter> _searches = new();
    private ulong _joined;
    private LobbyTags? _hosted;

    private LobbyBrowserPanel NewPanel(string language)
    {
        _searches.Clear();
        var panel = AutoFree(new LobbyBrowserPanel(f => _searches.Add(f), id => _joined = id, t => _hosted = t)
        {
            DefaultLanguage = language,
        })!;
        panel._Ready();
        return panel;
    }

    private static T Action<T>(Node root, string action) where T : Node
    {
        foreach (var node in root.FindChildren("*", typeof(T).Name, true, false))
            if (node.HasMeta("action") && node.GetMeta("action").AsString() == action) return (T)node;
        throw new KeyNotFoundException(action);
    }

    [TestCase]
    public void Ready_Spielsprache_SuchtSofortInDieserSprache()
    {
        // Vorbereiten und Ausführen
        var panel = NewPanel("en_US");
        // Prüfen
        AssertThat(_searches.Count).IsEqual(1);
        AssertThat(_searches[0]).IsEqual(new LobbyFilter("en", null));
        AssertThat(panel.Tags()).IsEqual(new LobbyTags("en", LobbyAge.Ab16));
    }

    [TestCase]
    public void Altersfilter_StreamSafe_SuchtNeuUndHostetStreamSafe()
    {
        // Vorbereiten
        var panel = NewPanel("de");
        var age = Action<OptionButton>(panel, "filter_age");
        // Ausführen
        age.Select(2);
        age.EmitSignal(OptionButton.SignalName.ItemSelected, 2);
        Action<Button>(panel, "host_public").EmitSignal(BaseButton.SignalName.Pressed);
        // Prüfen
        AssertThat(_searches[^1]).IsEqual(new LobbyFilter("de", LobbyAge.StreamSafe));
        AssertThat(_hosted).IsEqual(new LobbyTags("de", LobbyAge.StreamSafe));
    }

    [TestCase]
    public void Show_ZweiLobbys_ZeigtZeilenMitBeitreten()
    {
        // Vorbereiten
        var panel = NewPanel("de");
        // Ausführen
        panel.Show(new[]
        {
            new LobbyListing(11, "Anna", "de", LobbyAge.Ab16, Protocol.Version, 4, 8),
            new LobbyListing(12, "Ben", "de", LobbyAge.StreamSafe, Protocol.Version, 2, 8),
        });
        Action<Button>(panel, "join_12").EmitSignal(BaseButton.SignalName.Pressed);
        // Prüfen
        AssertThat(_joined).IsEqual(12ul);
        AssertThat(Action<Button>(panel, "join_11")).IsNotNull();
    }
}
