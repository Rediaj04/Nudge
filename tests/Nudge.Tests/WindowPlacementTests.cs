using System.Drawing;

namespace Nudge.Tests;

public class WindowPlacementTests
{
    private static readonly Size DefaultSize = new(920, 676);

    [Fact]
    public void KeepsPositionThatIsFullyVisible()
    {
        var area = new Rectangle(0, 0, 1920, 1040);

        var result = WindowPlacement.ClampToArea(new Point(120, 90), DefaultSize, area);

        Assert.Equal(new Point(120, 90), result);
    }

    [Fact]
    public void PullsBackWindowFromFarRightAndBottom()
    {
        var area = new Rectangle(0, 0, 1920, 1040);

        var result = WindowPlacement.ClampToArea(new Point(5000, 5000), DefaultSize, area);

        Assert.Equal(new Point(1760, 980), result);
    }

    [Fact]
    public void LeavesEnoughTitleBarVisibleOnTheLeft()
    {
        var area = new Rectangle(0, 0, 1920, 1040);

        var result = WindowPlacement.ClampToArea(new Point(-5000, -5000), DefaultSize, area);

        Assert.Equal(new Point(-760, 0), result);
    }

    [Fact]
    public void WorksOnASecondMonitorWithNegativeCoordinates()
    {
        var area = new Rectangle(-1920, 0, 1920, 1040);

        var result = WindowPlacement.ClampToArea(new Point(-1800, 100), DefaultSize, area);

        Assert.Equal(new Point(-1800, 100), result);
    }

    [Fact]
    public void DoesNotThrowWhenTheAreaIsSmallerThanTheWindow()
    {
        var area = new Rectangle(0, 0, 100, 40);

        var result = WindowPlacement.ClampToArea(new Point(10, 10), DefaultSize, area);

        Assert.True(result.Y >= area.Top);
    }
}
