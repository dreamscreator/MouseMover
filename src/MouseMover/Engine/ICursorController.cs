using System.Drawing;

namespace MouseMover.Engine;

/// <summary>
/// Abstraction over OS cursor operations for testability and clean separation.
/// </summary>
public interface ICursorController
{
    bool TryGetPosition(out Point position);
    bool SetPosition(int x, int y);
    bool IsAnyMouseButtonPressed();
}
