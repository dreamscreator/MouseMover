using System.Drawing;
using MouseMover.Config;

namespace MouseMover.Monitors;

/// <summary>
/// Selects random target coordinates strictly inside real monitor surfaces,
/// avoiding dead zones between monitors and avoiding repeating nearby coordinates.
/// </summary>
public sealed class TargetSelector
{
    private readonly IMonitorProvider _monitorProvider;
    private readonly Random _random;

    public TargetSelector(IMonitorProvider monitorProvider, Random? random = null)
    {
        _monitorProvider = monitorProvider ?? throw new ArgumentNullException(nameof(monitorProvider));
        _random = random ?? Random.Shared;
    }

    public Point SelectNextTarget(Point currentPosition)
    {
        IReadOnlyList<Rectangle> monitors = _monitorProvider.GetMonitorBounds();
        if (monitors.Count == 0)
        {
            return currentPosition;
        }

        Point bestCandidate = currentPosition;
        double bestDistance = -1;

        for (int attempt = 0; attempt < MotionConfig.MaxTargetPickAttempts; attempt++)
        {
            Rectangle monitor = PickWeightedMonitor(monitors);
            Point candidate = PickPointInMonitor(monitor);

            double dx = candidate.X - currentPosition.X;
            double dy = candidate.Y - currentPosition.Y;
            double distance = Math.Sqrt(dx * dx + dy * dy);

            if (distance >= MotionConfig.MinTargetDistancePx)
            {
                return candidate;
            }

            if (distance > bestDistance)
            {
                bestDistance = distance;
                bestCandidate = candidate;
            }
        }

        return bestCandidate;
    }

    public static bool IsPointInAnyMonitor(Point point, IReadOnlyList<Rectangle> monitors)
    {
        for (int i = 0; i < monitors.Count; i++)
        {
            if (monitors[i].Contains(point))
            {
                return true;
            }
        }

        return false;
    }

    private Rectangle PickWeightedMonitor(IReadOnlyList<Rectangle> monitors)
    {
        if (monitors.Count == 1)
        {
            return monitors[0];
        }

        long totalArea = 0;
        for (int i = 0; i < monitors.Count; i++)
        {
            totalArea += (long)monitors[i].Width * monitors[i].Height;
        }

        if (totalArea <= 0)
        {
            return monitors[_random.Next(monitors.Count)];
        }

        long roll = _random.NextInt64(totalArea);
        long cumulative = 0;

        for (int i = 0; i < monitors.Count; i++)
        {
            cumulative += (long)monitors[i].Width * monitors[i].Height;
            if (roll < cumulative)
            {
                return monitors[i];
            }
        }

        return monitors[^1];
    }

    private Point PickPointInMonitor(Rectangle monitor)
    {
        int marginX = Math.Min(MotionConfig.ScreenEdgeMarginPx, Math.Max(0, (monitor.Width - 2) / 4));
        int marginY = Math.Min(MotionConfig.ScreenEdgeMarginPx, Math.Max(0, (monitor.Height - 2) / 4));

        int minX = monitor.Left + marginX;
        int maxX = monitor.Right - marginX;
        int minY = monitor.Top + marginY;
        int maxY = monitor.Bottom - marginY;

        if (maxX <= minX)
        {
            minX = monitor.Left;
            maxX = monitor.Right;
        }

        if (maxY <= minY)
        {
            minY = monitor.Top;
            maxY = monitor.Bottom;
        }

        int x = _random.Next(minX, maxX);
        int y = _random.Next(minY, maxY);
        return new Point(x, y);
    }
}
