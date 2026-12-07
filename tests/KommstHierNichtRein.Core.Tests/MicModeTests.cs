using KommstHierNichtRein.Core.Voice;
using Xunit;

namespace KommstHierNichtRein.Core.Tests;

public class MicModeTests
{
    [Theory]
    [InlineData(MicMode.Open, true, false, true)]
    [InlineData(MicMode.Open, true, true, true)]
    [InlineData(MicMode.Open, false, true, false)]
    [InlineData(MicMode.PushToTalk, true, false, false)]
    [InlineData(MicMode.PushToTalk, true, true, true)]
    [InlineData(MicMode.PushToTalk, false, true, false)]
    public void Transmit_follows_mode_mic_and_key(MicMode mode, bool micOn, bool keyHeld, bool expected) =>
        Assert.Equal(expected, MicControl.Transmit(mode, micOn, keyHeld));

    [Fact]
    public void Gate_only_in_open_mode()
    {
        Assert.True(MicControl.UseGate(MicMode.Open));
        Assert.False(MicControl.UseGate(MicMode.PushToTalk));
    }

    [Theory]
    [InlineData("push_to_talk", MicMode.PushToTalk)]
    [InlineData(" PUSH_TO_TALK ", MicMode.PushToTalk)]
    [InlineData("open", MicMode.Open)]
    [InlineData("", MicMode.Open)]
    [InlineData(null, MicMode.Open)]
    [InlineData("quatsch", MicMode.Open)]
    public void Parse_defaults_to_open(string? value, MicMode expected) =>
        Assert.Equal(expected, MicControl.Parse(value));

    [Theory]
    [InlineData(MicMode.Open)]
    [InlineData(MicMode.PushToTalk)]
    public void Format_round_trips(MicMode mode) =>
        Assert.Equal(mode, MicControl.Parse(MicControl.Format(mode)));
}
