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
