namespace Nudge.Tests;

public class MacroTimingTests
{
    [Theory]
    [InlineData(0.01, 0.1)]
    [InlineData(10.0, 5.0)]
    [InlineData(2.0, 2.0)]
    public void ClampsSpeedToSupportedRange(double input, double expected)
    {
        Assert.Equal(expected, MacroTiming.ClampSpeed(input));
    }

    [Fact]
    public void TreatsNaNAsNormalSpeed()
    {
        Assert.Equal(1.0, MacroTiming.ClampSpeed(double.NaN));
    }

    [Theory]
    [InlineData(1000, 2.0, 500)]
    [InlineData(1000, 0.5, 2000)]
    [InlineData(1000, 0.0, 10000)]
    [InlineData(1000, 10.0, 200)]
    [InlineData(5, 5.0, 1)]
    [InlineData(0, 1.0, 0)]
    [InlineData(-50, 1.0, 0)]
    public void ScalesDelayBySpeed(int delay, double speed, int expected)
    {
        Assert.Equal(expected, MacroTiming.ScaleDelay(delay, speed));
    }

    [Fact]
    public void DoesNotOverflowWithExtremeValues()
    {
        Assert.Equal(int.MaxValue, MacroTiming.ScaleDelay(int.MaxValue, 0.1));
    }
}
