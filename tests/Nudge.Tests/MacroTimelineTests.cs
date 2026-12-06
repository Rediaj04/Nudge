namespace Nudge.Tests;

public class MacroTimelineTests
{
    [Fact]
    public void EstimatesDelaysScaledBySpeed()
    {
        var events = new[]
        {
            new MacroEvent { Kind = MacroEventKind.KeyDown, Delay = 100 },
            new MacroEvent { Kind = MacroEventKind.KeyUp, Delay = 200 },
        };

        Assert.Equal(150, MacroTimeline.EstimateLoopMs(events, 2.0));
    }

    [Fact]
    public void AddsSendOverheadForMouseActions()
    {
        var events = new[]
        {
            new MacroEvent { Kind = MacroEventKind.MouseDown, Delay = 100 },
        };

        Assert.Equal(105, MacroTimeline.EstimateLoopMs(events, 1.0));
    }

    [Theory]
    [InlineData(0, 100, 0)]
    [InlineData(50, 200, 25)]
    [InlineData(200, 200, 100)]
    [InlineData(500, 200, 100)]
    [InlineData(-10, 200, 0)]
    public void ComputesPercentWithinBounds(long elapsed, long total, int expected)
    {
        Assert.Equal(expected, MacroTimeline.Percent(elapsed, total));
    }

    [Fact]
    public void EmptyTimelineIsComplete()
    {
        Assert.Equal(100, MacroTimeline.Percent(10, 0));
    }
}
