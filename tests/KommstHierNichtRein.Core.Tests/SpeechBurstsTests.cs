using KommstHierNichtRein.Core.Voice;
using Xunit;

namespace KommstHierNichtRein.Core.Tests;

public class SpeechBurstsTests
{
    private const double Frame = 20;

    private static BurstEvent Feed(SpeechBursts b, float level, double ms)
    {
        var all = BurstEvent.None;
        for (double t = 0; t < ms; t += Frame) all |= b.Push(level, Frame);
        return all;
    }

    [Fact]
    public void Three_separate_bursts_are_three_words()
    {
        var b = new SpeechBursts();
        for (int i = 0; i < 3; i++)
        {
            Assert.True(Feed(b, 0.6f, 200).HasFlag(BurstEvent.Word));
            Feed(b, 0f, 200);
        }
        Assert.Equal(3, b.Words);
    }

    [Fact]
    public void Short_click_is_not_a_word()
    {
        var b = new SpeechBursts();
        Assert.Equal(BurstEvent.None, Feed(b, 0.9f, 40));
        Feed(b, 0f, 300);
        Assert.Equal(0, b.Words);
        Assert.False(b.Talking);
    }

    [Fact]
    public void Bursts_with_tiny_gap_count_once()
    {
        var b = new SpeechBursts();
        Feed(b, 0.6f, 200);
        Feed(b, 0f, 60);
        Feed(b, 0.6f, 200);
        Assert.Equal(1, b.Words);
    }

    [Fact]
    public void Hysteresis_keeps_a_dipping_word_together()
    {
        var b = new SpeechBursts();
        Feed(b, 0.5f, 100);
        Feed(b, 0.15f, 100);
        Feed(b, 0.5f, 100);
        Assert.Equal(1, b.Words);
    }

    [Fact]
    public void Talk_ends_after_silence_once()
    {
        var b = new SpeechBursts();
        Feed(b, 0.6f, 300);
        Assert.True(b.Talking);
        Assert.Equal(BurstEvent.None, Feed(b, 0f, 300));
        Assert.True(Feed(b, 0f, 200).HasFlag(BurstEvent.TalkEnded));
        Assert.False(b.Talking);
        Assert.Equal(BurstEvent.None, Feed(b, 0f, 1000));
    }

    [Fact]
    public void Click_during_pause_does_not_restart_the_gap()
    {
        var b = new SpeechBursts();
        Feed(b, 0.6f, 200);
        Feed(b, 0f, 100);
        Feed(b, 0.9f, 20);
        Assert.True(Feed(b, 0f, 300).HasFlag(BurstEvent.TalkEnded));
    }

    [Fact]
    public void Reset_clears_words_but_not_talking()
    {
        var b = new SpeechBursts();
        Feed(b, 0.6f, 200);
        b.Reset();
        Assert.Equal(0, b.Words);
        Assert.True(b.Talking);
    }
}
