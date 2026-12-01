using MouseMover.Config;
using MouseMover.Interop;

namespace MouseMover.Hotkeys;

/// <summary>
/// Registers and listens for global emergency hotkeys (Ctrl+Alt+S to stop, Ctrl+Alt+Q to quit).
/// </summary>
public sealed class GlobalHotkeyService : NativeWindow, IDisposable
{
    private bool _disposed;

    public bool IsStopHotkeyRegistered { get; private set; }
    public bool IsQuitHotkeyRegistered { get; private set; }

    public event EventHandler? StopRequested;
    public event EventHandler? QuitRequested;

    public GlobalHotkeyService()
    {
        CreateHandle(new CreateParams());
    }

    public bool RegisterAll()
    {
        uint modifiers = NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT | NativeMethods.MOD_NOREPEAT;

        IsStopHotkeyRegistered = NativeMethods.RegisterHotKey(
            Handle,
            MotionConfig.HotkeyStopId,
            modifiers,
            (uint)Keys.S);

        IsQuitHotkeyRegistered = NativeMethods.RegisterHotKey(
            Handle,
            MotionConfig.HotkeyQuitId,
            modifiers,
            (uint)Keys.Q);

        return IsStopHotkeyRegistered;
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == NativeMethods.WM_HOTKEY)
        {
            int id = m.WParam.ToInt32();
            if (id == MotionConfig.HotkeyStopId)
            {
                StopRequested?.Invoke(this, EventArgs.Empty);
                return;
            }

            if (id == MotionConfig.HotkeyQuitId)
            {
                QuitRequested?.Invoke(this, EventArgs.Empty);
                return;
            }
        }

        base.WndProc(ref m);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        if (Handle != IntPtr.Zero)
        {
            if (IsStopHotkeyRegistered)
            {
                NativeMethods.UnregisterHotKey(Handle, MotionConfig.HotkeyStopId);
                IsStopHotkeyRegistered = false;
            }

            if (IsQuitHotkeyRegistered)
            {
                NativeMethods.UnregisterHotKey(Handle, MotionConfig.HotkeyQuitId);
                IsQuitHotkeyRegistered = false;
            }

            DestroyHandle();
        }
    }
}
