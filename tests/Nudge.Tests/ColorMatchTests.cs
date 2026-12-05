using System.Drawing;

namespace Nudge.Tests;

public class ColorMatchTests
{
    [Fact]
    public void ExactColorMatchesWithZeroTolerance()
    {
        Assert.True(ColorMatch.IsMatch(255, 0, 0, Color.Red, 0));
    }

    [Theory]
    [InlineData(124, true)]
    [InlineData(76, true)]
    [InlineData(125, false)]
    [InlineData(75, false)]
    public void HonoursToleranceBoundaryOnEachChannel(int channel, bool expected)
    {
        var target = Color.FromArgb(100, 100, 100);

        Assert.Equal(expected, ColorMatch.IsMatch(channel, 100, 100, target, 24));
    }

    [Fact]
    public void FailsWhenOnlyOneChannelIsOutsideTolerance()
    {
        var target = Color.FromArgb(100, 100, 100);

        Assert.False(ColorMatch.IsMatch(100, 100, 125, target, 24));
    }

    [Fact]
    public void MaximumToleranceMatchesAnyColor()
    {
        Assert.True(ColorMatch.IsMatch(0, 255, 50, Color.Red, 255));
    }
}
