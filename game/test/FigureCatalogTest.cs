using System.Collections.Generic;
using System.Linq;
using Godot;
using GdUnit4;
using KommstHierNichtRein.Avatars;
using KommstHierNichtRein.Cards;
using KommstHierNichtRein.World;
using static GdUnit4.Assertions;

namespace KommstHierNichtRein.Tests;

/// <summary>Aussehen der Rollen (<c>figures.json</c>), Bewegung der Figuren und Deko der Clubs.</summary>
[TestSuite]
[RequireGodotRuntime]
public class FigureCatalogTest
{
    private static Avatar NewAvatar()
    {
        var avatar = AutoFree(new Avatar(Colors.White))!;
        avatar._Ready();
        return avatar;
    }

    [TestCase]
    public void JedeRolle_HatEigenenKoerperOderAussehen()
    {
        // Ausführen
        var nackt = CardData.Load().Roles
            .Where(r => r.Props?.ContainsKey("body") != true && !FigureCatalog.All.ContainsKey(r.Id)).Select(r => r.Id).ToList();
        // Prüfen
        AssertThat(string.Join(", ", nackt)).IsEqual("");
    }

    [TestCase]
    public void JedesAussehen_FindetSeineModelle()
    {
        // Ausführen
        var fehlt = FigureCatalog.All.SelectMany(f => new[] { ("hair", f.Value.Hair), ("beard", f.Value.Beard), ("outfit", f.Value.Outfit) })
            .Where(m => m.Item2 is not null).Select(m => PropCatalog.ModelName(m.Item1, m.Item2!)).Distinct()
            .Where(name => !ResourceLoader.Exists(Ps1Model.Folder + name + ".glb")).ToList();
        // Prüfen
        AssertThat(string.Join(", ", fehlt)).IsEqual("");
    }

    [TestCase]
    public void SetRole_GeschlossenerHut_VerdecktNurDenOberenTeilDerFrisur()
    {
        // Vorbereiten
        var avatar = NewAvatar();
        var role = CardData.Load().Roles.First(r => r.Id == "role.cowboy_lost_horse");
        // Ausführen
        avatar.SetRole(role);
        // Prüfen
        var hair = avatar.FindChild("hair_short", true, false);
        AssertThat(hair).IsNotNull();
        AssertThat(((Node3D)hair!.FindChild("oben_haar", true, false)).Visible).IsFalse();
        AssertThat(((Node3D)hair.FindChild("haar_nacken", true, false)).Visible).IsTrue();
    }

    [TestCase]
    public void Rollenwechsel_NachBewegung_KehrtInDieGrundhaltungZurueck()
    {
        // Vorbereiten
        var avatar = NewAvatar();
        var roles = CardData.Load().Roles;
        var arm = (Node3D)avatar.FindChild("hand_r", true, false);
        var rest = arm.Position;
        // Ausführen: jubeln, dabei mehrmals die Rolle wechseln, auch über einen eigenen Körper
        avatar.Mood = Mood.Cheer;
        foreach (var id in new[] { "role.live_influencer", "role.duck_bath", "role.wizard_wifi", "role.robot_waiter" })
        {
            avatar.SetRole(roles.First(r => r.Id == id));
            for (int i = 0; i < 40; i++) avatar._Process(0.05);
        }
        avatar.Mood = Mood.None;
        avatar.SetRole(null, 1);
        // Prüfen: ohne Jubel hängt die Hand wieder dort, wo das Modell sie hat
        AssertThat(arm.Position.DistanceTo(rest)).IsLess(0.06f);
    }

    [TestCase]
    public void Alltagsgast_GleicheNummer_SiehtImmerGleichAus() =>
        AssertThat(FigureCatalog.Casual(3) == FigureCatalog.Casual(3)).IsTrue();

    [TestCase]
    public void Deko_JederClub_BautEtwasAnderesAuf()
    {
        // Vorbereiten
        var decor = AutoFree(new ClubDecor())!;
        decor._Ready();
        var seen = new HashSet<int>();
        // Ausführen
        foreach (var club in CardData.LoadLooks().Keys)
        {
            decor.Apply(club);
            seen.Add(decor.GetChild(decor.GetChildCount() - 1).GetChildCount());
        }
        // Prüfen: die Zahl der Teile verrät, dass kein Club auf den Hinterhof zurückfällt
        AssertThat(seen.Count).IsGreaterEqual(7);
    }
}
