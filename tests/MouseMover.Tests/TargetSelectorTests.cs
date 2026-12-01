using System.Drawing;
using MouseMover.Monitors;
using Xunit;

namespace MouseMover.Tests;

public class TargetSelectorTests
{
    private sealed class FakeMonitorProvider : IMonitorProvider
    {
        private readonly IReadOnlyList<Rectangle> _monitors;
        public FakeMonitorProvider(params Rectangle[] monitors) => _monitors = monitors;
        public IReadOnlyList<Rectangle> GetMonitorBounds() => _monitors;
    }

    [Fact]
    public void SelectNextTarget_MultiMonitorWithNegativeCoordsAndDeadZones_AlwaysInsideRealMonitors()
    {
        // Left monitor: (-1920, 0, 1920, 1080)
        // Primary monitor: (0, 0, 2560, 1440)
        // Top monitor: (0, -1080, 1920, 1080)
        // Note: (-1920, -1080, 1920, 1080) and (0, 1080...) regions include dead zones.
        var monitors = new[]
        {
            new Rectangle(-1920, 0, 1920, 1080),
            new Rectangle(0, 0, 2560, 1440),
            new Rectangle(0, -1080, 1920, 1080)
        };

        var selector = new TargetSelector(new FakeMonitorProvider(monitors), new Random(42));
        Point current = new(500, 500);

        for (int i = 0; i < 200; i++)
        {
            Point next = selector.SelectNextTarget(current);
            Assert.True(TargetSelector.IsPointInAnyMonitor(next, monitors), $"Point {next} fell outside real monitors.");
            Assert.NotEqual(current, next);
            current = next;
        }
    }

    [Fact]
    public void SelectNextTarget_EmptyMonitorList_ReturnsCurrentPosition()
    {
        var selector = new TargetSelector(new FakeMonitorProvider());
        var current = new Point(120, 340);

        Assert.Equal(current, selector.SelectNextTarget(current));
    }
}
