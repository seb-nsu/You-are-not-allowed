using System.Collections.Generic;
using Godot;
using GdUnit4;
using KommstHierNichtRein.Avatars;
using static GdUnit4.Assertions;

namespace KommstHierNichtRein.Tests;

/// <summary>Figuren-Props (3.2): Hut, Brille und Accessoire hängen am Slot aus <c>props.json</c>.</summary>
[TestSuite]
[RequireGodotRuntime]
public class AvatarPropsTest
{
    private static Avatar NewAvatar()
    {
        var avatar = AutoFree(new Avatar(Colors.White))!;
        avatar._Ready();
        return avatar;
    }

    [TestCase]
    public void SlotOf_HutHandUndGetragen_LiefertSlotAusPropsJson()
    {
        // Ausführen und Prüfen: Katalog aus game/data/props/props.json
        AssertThat(PropCatalog.All.Count).IsGreaterEqual(90);
        AssertThat(PropCatalog.SlotOf("accessory", "cape")).IsEqual(PropCatalog.BodySlot);
        AssertThat(PropCatalog.SlotOf("accessory", "wand")).IsEqual("hand_socket");
        AssertThat(PropCatalog.SlotOf("hat", "cowboy_hat")).IsEqual("hat_socket");
        AssertThat(PropCatalog.SlotOf("accessory", "gibt_es_nicht")).IsEqual("hand_socket");
    }

    [TestCase]
    public void SetHat_CowboyHut_HaengtAmHutSocket()
    {
        // Vorbereiten
        var avatar = NewAvatar();
        // Ausführen
        avatar.SetHat("cowboy_hat");
        // Prüfen
        AssertThat(avatar.HatId).IsEqual("cowboy_hat");
        var hat = avatar.FindChild("hat_cowboy_hat", true, false);
        AssertThat(hat).IsNotNull();
        AssertThat(hat!.GetParent().Name.ToString()).IsEqual("hat_socket");
    }

    [TestCase]
    public void SetAccessory_Handprop_HaengtAmHandSocket()
    {
        // Vorbereiten
        var avatar = NewAvatar();
        // Ausführen
        avatar.SetAccessory("wand");
        // Prüfen
        AssertThat(avatar.AccessoryId).IsEqual("wand");
        var prop = avatar.FindChild("accessory_wand", true, false);
        AssertThat(prop).IsNotNull();
        AssertThat(prop!.GetParent().Name.ToString()).IsEqual("hand_socket");
    }

    [TestCase]
    public void SetAccessory_Umhang_HaengtAnDerModellWurzel()
    {
        // Vorbereiten
        var avatar = NewAvatar();
        // Ausführen
        avatar.SetAccessory("cape");
        // Prüfen
        AssertThat(avatar.AccessoryId).IsEqual("cape");
        var prop = avatar.FindChild("accessory_cape", true, false);
        AssertThat(prop).IsNotNull();
        AssertThat(prop!.GetParent().Name.ToString()).IsEqual("gast_grundkoerper");
    }

    [TestCase]
    public void SetAccessory_FehlendeDatei_OhneAccessoire()
    {
        // Vorbereiten
        var avatar = NewAvatar();
        // Ausführen
        avatar.SetAccessory("gibt_es_nicht");
        // Prüfen
        AssertThat(avatar.AccessoryId).IsNull();
    }

    [TestCase]
    public void SetAccessory_Null_NimmtAccessoireAb()
    {
        // Vorbereiten
        var avatar = NewAvatar();
        avatar.SetAccessory("wand");
        // Ausführen
        avatar.SetAccessory(null);
        // Prüfen
        AssertThat(avatar.AccessoryId).IsNull();
    }

    [TestCase]
    public void SetProps_RollenkarteMitAccessoire_SetztAlleDrei()
    {
        // Vorbereiten
        var avatar = NewAvatar();
        var props = new Dictionary<string, string>
        {
            ["hat"] = "top_hat", ["glasses"] = "monocle", ["accessory"] = "briefcase",
        };
        // Ausführen
        avatar.SetProps(props);
        // Prüfen
        AssertThat(avatar.HatId).IsEqual("top_hat");
        AssertThat(avatar.GlassesId).IsEqual("monocle");
        AssertThat(avatar.AccessoryId).IsEqual("briefcase");
    }

    [TestCase]
    public void SlotOf_Koerper_LiefertRoot()
    {
        // Ausführen und Prüfen
        AssertThat(PropCatalog.SlotOf("body", "penguin")).IsEqual(PropCatalog.RootSlot);
        AssertThat(PropCatalog.SlotOf("body", "gibt_es_nicht")).IsEqual(PropCatalog.RootSlot);
    }

    [TestCase]
    public void SetBody_Pinguin_ErsetztGastUndHatSockets()
    {
        // Vorbereiten
        var avatar = NewAvatar();
        // Ausführen
        avatar.SetBody("penguin");
        // Prüfen
        AssertThat(avatar.BodyId).IsEqual("penguin");
        var body = avatar.FindChild("body_penguin", true, false) as Node3D;
        AssertThat(body).IsNotNull();
        AssertThat(body!.Visible).IsTrue();
        AssertThat((avatar.FindChild("gast_grundkoerper", true, false) as Node3D)!.Visible).IsFalse();
        foreach (var socket in new[] { "head", "jaw_pivot", "hat_socket", "glasses_socket", "hand_socket" })
            AssertThat(body.FindChild(socket, true, false)).IsNotNull();
    }

    [TestCase]
    public void SetBody_JederKoerperAusDenRollen_HatAlleSockets()
    {
        // Vorbereiten
        var avatar = NewAvatar();
        foreach (var entry in PropCatalog.All)
        {
            if (entry.Kind != "body") continue;
            // Ausführen
            avatar.SetBody(entry.Id);
            // Prüfen
            AssertThat(avatar.BodyId).IsEqual(entry.Id);
            var body = avatar.FindChild("body_" + entry.Id, true, false) as Node3D;
            AssertThat(body).IsNotNull();
            foreach (var socket in new[] { "head", "jaw_pivot", "hat_socket", "glasses_socket", "hand_socket" })
                AssertThat(body!.FindChild(socket, true, false)).IsNotNull();
        }
    }

    [TestCase]
    public void SetProps_FroschMitKrone_HutSitztAmSocketDesKoerpers()
    {
        // Vorbereiten
        var avatar = NewAvatar();
        // Ausführen
        avatar.SetProps(new Dictionary<string, string> { ["body"] = "frog", ["hat"] = "crown" });
        // Prüfen
        var hat = avatar.FindChild("hat_crown", true, false);
        AssertThat(hat).IsNotNull();
        AssertThat(hat!.GetParent().Name.ToString()).IsEqual("hat_socket");
        AssertThat(avatar.FindChild("body_frog", true, false)!.IsAncestorOf(hat)).IsTrue();
    }

    [TestCase]
    public void SetBody_NachHut_HutWandertMit()
    {
        // Vorbereiten
        var avatar = NewAvatar();
        avatar.SetGlasses("sunglasses");
        // Ausführen
        avatar.SetBody("yeti");
        // Prüfen
        AssertThat(avatar.GlassesId).IsEqual("sunglasses");
        var glasses = avatar.FindChild("glasses_sunglasses", true, false);
        AssertThat(glasses).IsNotNull();
        AssertThat(avatar.FindChild("body_yeti", true, false)!.IsAncestorOf(glasses)).IsTrue();
    }

    [TestCase]
    public void SetBody_FehlendeDatei_BleibtGrundkoerper()
    {
        // Vorbereiten
        var avatar = NewAvatar();
        avatar.SetHat("cap");
        // Ausführen
        avatar.SetBody("gibt_es_nicht");
        // Prüfen
        AssertThat(avatar.BodyId).IsNull();
        AssertThat((avatar.FindChild("gast_grundkoerper", true, false) as Node3D)!.Visible).IsTrue();
        AssertThat(avatar.FindChild("hat_cap", true, false)!.GetParent().Name.ToString()).IsEqual("hat_socket");
    }

    [TestCase]
    public void SetBody_Null_ZurueckZumGast()
    {
        // Vorbereiten
        var avatar = NewAvatar();
        avatar.SetBody("robot");
        // Ausführen
        avatar.SetBody(null);
        // Prüfen
        AssertThat(avatar.BodyId).IsNull();
        AssertThat((avatar.FindChild("gast_grundkoerper", true, false) as Node3D)!.Visible).IsTrue();
    }

    [TestCase]
    public void SetProps_KoerperWechselMitBrille_BrilleSitztAmNeuenKoerper()
    {
        // Vorbereiten: Rollenkarte mit Körper und Brille, wie die Straße sie Runde für Runde setzt
        var avatar = NewAvatar();
        avatar.SetProps(new Dictionary<string, string> { ["body"] = "frog", ["glasses"] = "sunglasses" });
        // Ausführen: nächste Runde, anderer Körper, Brille hing am alten Körper
        avatar.SetProps(new Dictionary<string, string> { ["body"] = "yeti", ["glasses"] = "sunglasses" });
        // Prüfen
        AssertThat(avatar.BodyId).IsEqual("yeti");
        AssertThat(avatar.FindChild("body_frog", true, false)).IsNull();
        var glasses = avatar.FindChild("glasses_sunglasses", true, false);
        AssertThat(glasses).IsNotNull();
        AssertThat(avatar.FindChild("body_yeti", true, false)!.IsAncestorOf(glasses)).IsTrue();
    }

    [TestCase]
    public void SetProps_KoerperAbMitHut_HutSitztWiederAmGast()
    {
        // Vorbereiten
        var avatar = NewAvatar();
        avatar.SetProps(new Dictionary<string, string> { ["body"] = "frog", ["hat"] = "crown" });
        // Ausführen
        avatar.SetProps(new Dictionary<string, string> { ["hat"] = "crown" });
        // Prüfen
        var hat = avatar.FindChild("hat_crown", true, false);
        AssertThat(hat).IsNotNull();
        AssertThat(avatar.FindChild("gast_grundkoerper", true, false)!.IsAncestorOf(hat)).IsTrue();
    }
}
