using System.Drawing;
using MouseMover.Interop;

namespace MouseMover.Engine;

/// <summary>
/// Win32 implementation of <see cref="ICursorController"/> using P/Invoke.
/// </summary>
public sealed class Win32CursorController : ICursorController
{
    public bool TryGetPosition(out Point position)
    {
        if (NativeMethods.GetCursorPos(out NativeMethods.POINT pt))
        {
            position = new Point(pt.X, pt.Y);
            return true;
        }

        position = Point.Empty;
        return false;
    }

    public bool SetPosition(int x, int y)
    {
        return NativeMethods.SetCursorPos(x, y);
    }

    public bool IsAnyMouseButtonPressed()
    {
        return NativeMethods.IsAnyMouseButtonPressed();
    }
}
