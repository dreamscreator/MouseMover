using System.Drawing;

namespace MouseMover.Monitors;

/// <summary>
/// Provides the virtual-screen bounding rectangles of all connected monitors.
/// </summary>
public interface IMonitorProvider
{
    IReadOnlyList<Rectangle> GetMonitorBounds();
}
