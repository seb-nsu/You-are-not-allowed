using GdUnit4;
using KommstHierNichtRein.Audio;
using static GdUnit4.Assertions;

namespace KommstHierNichtRein.Tests;

/// <summary>Club-Musik je Club (ACE-Step-Loops) mit Platzhalter-Synth als Rückfall.</summary>
[TestSuite]
[RequireGodotRuntime]
public class ClubMusicTest
{
    [TestCase]
    public void MusicPath_ClubId_WirdZuDateinamen()
    {
        AssertThat(ClubBass.MusicPath("club.techno_bunker")).IsEqual("res://assets/music/club_techno_bunker.ogg");
    }

    [TestCase]
    public void SetClub_JederClub_HatEigenenLoop()
    {
        var json = Godot.Json.ParseString(Godot.FileAccess.GetFileAsString("res://data/clubs/clubs.json")).AsGodotDictionary();
        foreach (var club in json["clubs"].AsGodotArray())
        {
            string id = club.AsGodotDictionary()["id"].AsString();
            var bass = AutoFree(new ClubBass())!;
            bass._Ready();
            bass.SetClub(id);
            AssertThat(bass.IsSynth).OverrideFailureMessage(id + " hat keinen Loop").IsFalse();
            AssertThat(((Godot.AudioStreamOggVorbis)bass.Stream).Loop).IsTrue();
        }
    }

    [TestCase]
    public void SetClub_OhneLoop_BleibtBeimSynth()
    {
        // Vorbereiten
        var bass = AutoFree(new ClubBass())!;
        bass._Ready();
        // Ausführen
        bass.SetClub("club.gibt_es_nicht");
        // Prüfen
        AssertThat(bass.ClubId).IsEqual("club.gibt_es_nicht");
        AssertThat(bass.Stream is Godot.AudioStreamGenerator).IsTrue();
    }
}
