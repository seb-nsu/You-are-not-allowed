using System;
using System.Collections.Generic;
using Godot;
using KommstHierNichtRein.Core.Net;

namespace KommstHierNichtRein.UI;

/// <summary>
/// Öffentliche Lobbys suchen (Umsetzungsplan 5.5), Greybox: Filter nach Sprache und Alter, Liste mit Host, Sprache,
/// Alter und Plätzen, „Beitreten“ je Zeile und „Öffentlich hosten“ mit den gewählten Filtern als Aushang.
/// Knöpfe tragen wie im <see cref="LobbyPanel"/> in den Metadaten <c>action</c> einen Namen.
/// </summary>
public partial class LobbyBrowserPanel : CanvasLayer
{
    private readonly Action<LobbyFilter> _search;
    private readonly Action<ulong> _join;
    private readonly Action<LobbyTags> _host;
    private OptionButton _language = null!;
    private OptionButton _age = null!;
    private VBoxContainer _rows = null!;
    private Label _status = null!;

    public LobbyBrowserPanel(Action<LobbyFilter> search, Action<ulong> join, Action<LobbyTags> host)
    {
        _search = search;
        _join = join;
        _host = host;
    }

    public LobbyBrowserPanel() : this(_ => { }, _ => { }, _ => { }) { }

    /// <summary>Sprache der Lobbys, die man zuerst sieht: die des Spiels.</summary>
    public string DefaultLanguage { get; set; } = "de";

    public override void _Ready()
    {
        var panel = new PanelContainer { Position = new Vector2(24, 24), CustomMinimumSize = new Vector2(560, 0) };
        AddChild(panel);
        var box = new VBoxContainer();
        panel.AddChild(box);
        box.AddChild(Text(Tr("BROWSER_TITLE"), 24));

        var filters = new HBoxContainer();
        box.AddChild(filters);
        _language = Options("filter_lang", Tr("BROWSER_ANY_LANGUAGE"), Tr("LANG_DE"), Tr("LANG_EN"));
        _language.Selected = LobbyTags.NormalizeLanguage(DefaultLanguage) == "de" ? 1 : 2;
        _age = Options("filter_age", Tr("BROWSER_ANY_AGE"), Tr("AGE_16"), Tr("AGE_STREAM_SAFE"));
        filters.AddChild(_language);
        filters.AddChild(_age);
        filters.AddChild(Button("refresh", Tr("BROWSER_REFRESH"), Refresh));
        filters.AddChild(Button("host_public", Tr("BROWSER_HOST_PUBLIC"), () => _host(Tags())));
        // Der Filter betrifft nur Kartentexte, keine Altersgarantie (ChatGPT-Prüfung F165).
        box.AddChild(Text(Tr("BROWSER_VOICE_NOTE"), 13));

        _status = Text("", 14);
        box.AddChild(_status);
        _rows = new VBoxContainer();
        box.AddChild(_rows);
        Refresh();
    }

    /// <summary>Aktuelle Filterwahl.</summary>
    public LobbyFilter Filter => new(
        _language.Selected switch { 1 => "de", 2 => "en", _ => null },
        _age.Selected switch { 1 => LobbyAge.Ab16, 2 => LobbyAge.StreamSafe, _ => null });

    /// <summary>Aushang beim Hosten: Filter „egal“ nimmt die Spielsprache bzw. „ab 16“ (E-16, Grunddeck frech).</summary>
    public LobbyTags Tags() => new(Filter.Language ?? LobbyTags.NormalizeLanguage(DefaultLanguage), Filter.Age ?? LobbyAge.Ab16);

    public void SetSearching()
    {
        _status.Text = Tr("BROWSER_SEARCHING");
    }

    /// <summary>Trefferliste zeigen.</summary>
    public void Show(IReadOnlyList<LobbyListing> lobbies)
    {
        foreach (var c in _rows.GetChildren()) c.QueueFree();
        _status.Text = lobbies.Count == 0 ? Tr("BROWSER_NONE") : string.Format(Tr(lobbies.Count == 1 ? "BROWSER_FOUND_ONE" : "BROWSER_FOUND"), lobbies.Count);
        foreach (var lobby in lobbies)
        {
            var row = new HBoxContainer();
            row.AddChild(Text(string.Format(Tr("BROWSER_ROW"), lobby.Host, Tr(lobby.Language == "de" ? "LANG_DE" : "LANG_EN"),
                Tr(lobby.Age == LobbyAge.StreamSafe ? "AGE_STREAM_SAFE" : "AGE_16"), lobby.Members, lobby.MaxMembers), 18));
            ulong id = lobby.Id;
            row.AddChild(Button("join_" + id, Tr("BROWSER_JOIN"), () => _join(id)));
            _rows.AddChild(row);
        }
    }

    private void Refresh()
    {
        SetSearching();
        _search(Filter);
    }

    private OptionButton Options(string action, params string[] items)
    {
        var o = new OptionButton();
        foreach (var item in items) o.AddItem(item);
        o.Selected = 0;
        o.SetMeta("action", action);
        o.ItemSelected += _ => Refresh();
        return o;
    }

    private static Label Text(string text, int size)
    {
        var label = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        label.AddThemeFontSizeOverride("font_size", size);
        return label;
    }

    private static Button Button(string action, string text, Action pressed)
    {
        var b = new Button { Text = text };
        b.SetMeta("action", action);
        b.Pressed += pressed;
        return b;
    }
}
