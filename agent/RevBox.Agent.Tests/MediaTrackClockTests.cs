using RevBox.Agent;
using Xunit;

public class MediaTrackClockTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 18, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void ANewSongWithTheOldTimelineCountsFromTheTitleChange()
    {
        var clock = new MediaTrackClock();
        var stamp = T0;
        Assert.Equal(170_000, clock.PositionMs("spotify|A|x", stamp, T0.AddSeconds(10), 170_000, true, 1, 180_000));
        // song B arrives, the timeline is still A's (same stamp): counted from the change, not 180 s in
        Assert.Equal(0, clock.PositionMs("spotify|B|y", stamp, T0.AddSeconds(20), 180_000, true, 1, 200_000));
        Assert.Equal(5_000, clock.PositionMs("spotify|B|y", stamp, T0.AddSeconds(25), 180_000, true, 1, 200_000));
        // paused: it stays
        Assert.Equal(5_000, clock.PositionMs("spotify|B|y", stamp, T0.AddSeconds(30), 180_000, false, 1, 200_000));
        // the player's new timeline arrives: it is used again
        Assert.Equal(6_000, clock.PositionMs("spotify|B|y", T0.AddSeconds(31), T0.AddSeconds(31), 6_000, true, 1, 200_000));
    }

    [Fact]
    public void ANewSongWithItsOwnTimelineKeepsTheMeasuredPosition()
    {
        var clock = new MediaTrackClock();
        clock.PositionMs("app|A|x", T0, T0.AddSeconds(5), 5_000, true, 1, 100_000);
        Assert.Equal(1_000, clock.PositionMs("app|B|y", T0.AddSeconds(9), T0.AddSeconds(10), 1_000, true, 1, 100_000));
        // the first song seen at start: nothing to compare with, the timeline is trusted
        Assert.Equal(42_000, new MediaTrackClock().PositionMs("app|C|z", T0, T0.AddSeconds(42), 42_000, true, 1, 100_000));
    }
}
