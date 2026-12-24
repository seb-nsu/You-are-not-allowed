using System;
using System.Collections.Generic;
using Godot;
using KommstHierNichtRein.Core.Net;

namespace KommstHierNichtRein.UI;

/// <summary>
/// Öffentliche Lobbys suchen (Umsetzungsplan 5.5): Filter nach Sprache und Alter, Liste mit Host, Sprache,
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
        var box = Ui.Column(12, Ui.Heading(Tr("BROWSER_TITLE").ToUpper(), 40, Ui.Pink));
        box.CustomMinimumSize = new Vector2(680, 0);
        var panel = Ui.Panel(Ui.PanelBox(Ui.Pink, 22), box);
        panel.Theme = Ui.Theme;
        panel.Position = new Vector2(40, 40);
        AddChild(panel);

        var filters = Ui.Row(8);
        box.AddChild(filters);
        _language = Options("filter_lang", Tr("BROWSER_ANY_LANGUAGE"), Tr("LANG_DE"), Tr("LANG_EN"));
        _language.Selected = LobbyTags.NormalizeLanguage(DefaultLanguage) == "de" ? 1 : 2;
        _age = Options("filter_age", Tr("BROWSER_ANY_AGE"), Tr("AGE_16"), Tr("AGE_STREAM_SAFE"));
        filters.AddChild(_language);
        filters.AddChild(_age);
        filters.AddChild(Button("refresh", Tr("BROWSER_REFRESH"), Refresh, icon: "joker_second_chance"));
        filters.AddChild(Button("host_public", Tr("BROWSER_HOST_PUBLIC"), () => _host(Tags()), Ui.Look.Primary, "door"));
        // Der Filter betrifft nur Kartentexte, keine Altersgarantie (ChatGPT-Prüfung F165).
        box.AddChild(Text(Tr("BROWSER_VOICE_NOTE"), 13));

        _status = Text("", 14);
        box.AddChild(_status);
        _rows = Ui.Column(6);
        _rows.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, CustomMinimumSize = new Vector2(0, 330) };
        scroll.AddChild(_rows);
        box.AddChild(scroll);
        box.AddChild(Button("to_menu", Tr("MENU_BACK"), () => Boot.Game.Current?.ToMenu(), Ui.Look.Quiet));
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
        Ui.Clear(_rows);
        _status.Text = lobbies.Count == 0 ? Tr("BROWSER_NONE") : string.Format(Tr(lobbies.Count == 1 ? "BROWSER_FOUND_ONE" : "BROWSER_FOUND"), lobbies.Count);
        foreach (var lobby in lobbies)
        {
            ulong id = lobby.Id;
            var host = Ui.Text(lobby.Host, 19, Ui.Paper, Ui.Bold, wrap: false);
            host.ClipText = true;
            host.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            var facts = Text($"{Tr(lobby.Language == "de" ? "LANG_DE" : "LANG_EN")} · {Tr(lobby.Age == LobbyAge.StreamSafe ? "AGE_STREAM_SAFE" : "AGE_16")}", 15);
            facts.AutowrapMode = TextServer.AutowrapMode.Off;
            var seats = Ui.Row(4, Ui.Icon("player", 18, Ui.Muted), Ui.Heading($"{lobby.Members}/{lobby.MaxMembers}", 18, wrap: false));
            var row = Ui.Panel(Ui.Box(new Color(Ui.Paper, 0.07f), 8, 8), Ui.Row(14, host, facts, seats, Button("join_" + id, Tr("BROWSER_JOIN"), () => _join(id), Ui.Look.Primary)));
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

    private static Label Text(string text, int size) => Ui.Text(text, size, Ui.Muted);

    private static Button Button(string action, string text, Action pressed, Ui.Look look = Ui.Look.Normal, string? icon = null, int size = 16) =>
        Ui.Button(action, text, pressed, look, icon, size);
}
