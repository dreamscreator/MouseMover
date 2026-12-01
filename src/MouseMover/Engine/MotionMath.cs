using System.Drawing;

namespace MouseMover.Engine;

/// <summary>
/// Pure mathematical helpers for smooth cursor trajectory interpolation.
/// </summary>
public static class MotionMath
{
    /// <summary>
    /// Smooth cubic ease-in-out curve for t in [0, 1].
    /// </summary>
    public static double EaseInOutCubic(double t)
    {
        double clamped = Math.Clamp(t, 0.0, 1.0);
        return clamped < 0.5
            ? 4.0 * clamped * clamped * clamped
            : 1.0 - Math.Pow(-2.0 * clamped + 2.0, 3.0) / 2.0;
    }

    /// <summary>
    /// Linearly interpolates between start and end using a progress factor in [0, 1].
    /// </summary>
    public static Point Interpolate(Point start, Point end, double progress)
    {
        double clamped = Math.Clamp(progress, 0.0, 1.0);
        int x = (int)Math.Round(start.X + (end.X - start.X) * clamped);
        int y = (int)Math.Round(start.Y + (end.Y - start.Y) * clamped);
        return new Point(x, y);
    }
}
