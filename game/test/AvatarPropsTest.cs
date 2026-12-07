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
}
