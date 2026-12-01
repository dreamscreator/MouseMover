using System.Drawing;
using System.Runtime.InteropServices;
using MouseMover.Interop;

namespace MouseMover.Monitors;

/// <summary>
/// Queries Windows for all connected monitor rectangles in virtual-screen coordinates.
/// </summary>
public sealed class MonitorService : IMonitorProvider
{
    public IReadOnlyList<Rectangle> GetMonitorBounds()
    {
        var monitors = new List<Rectangle>();

        NativeMethods.EnumDisplayMonitors(
            IntPtr.Zero,
            IntPtr.Zero,
            (IntPtr hMonitor, IntPtr _, ref NativeMethods.RECT _, IntPtr _) =>
            {
                var info = new NativeMethods.MONITORINFO
                {
                    cbSize = Marshal.SizeOf<NativeMethods.MONITORINFO>()
                };

                if (NativeMethods.GetMonitorInfo(hMonitor, ref info))
                {
                    int width = info.rcMonitor.Right - info.rcMonitor.Left;
                    int height = info.rcMonitor.Bottom - info.rcMonitor.Top;
                    if (width > 0 && height > 0)
                    {
                        monitors.Add(new Rectangle(info.rcMonitor.Left, info.rcMonitor.Top, width, height));
                    }
                }

                return true;
            },
            IntPtr.Zero);

        if (monitors.Count == 0)
        {
            foreach (Screen screen in Screen.AllScreens)
            {
                monitors.Add(screen.Bounds);
            }
        }

        return monitors;
    }

    /// <summary>
    /// Ensures a window rectangle stays accessible within at least one visible monitor's working area.
    /// </summary>
    public static Point ClampWindowToMonitors(Rectangle windowBounds)
    {
        Screen[] screens = Screen.AllScreens;
        if (screens.Length == 0)
        {
            return windowBounds.Location;
        }

        Screen? bestScreen = null;
        int bestArea = -1;

        foreach (Screen screen in screens)
        {
            Rectangle intersection = Rectangle.Intersect(windowBounds, screen.WorkingArea);
            int area = intersection.Width * intersection.Height;
            if (area > bestArea)
            {
                bestArea = area;
                bestScreen = screen;
            }
        }

        if (bestScreen is null || bestArea <= 0)
        {
            bestScreen = Screen.FromRectangle(windowBounds);
        }

        Rectangle work = bestScreen.WorkingArea;
        int maxX = Math.Max(work.Left, work.Right - windowBounds.Width);
        int maxY = Math.Max(work.Top, work.Bottom - windowBounds.Height);

        int clampedX = Math.Clamp(windowBounds.X, work.Left, maxX);
        int clampedY = Math.Clamp(windowBounds.Y, work.Top, maxY);

        return new Point(clampedX, clampedY);
    }
}
