namespace MouseMover.Config;

/// <summary>
/// Centralized configuration constants for cursor movement, timing, hotkeys, and UI.
/// </summary>
public static class MotionConfig
{
    // Movement timing (milliseconds)
    public const int MinMoveDurationMs = 500;
    public const int MaxMoveDurationMs = 2500;

    public const int MinPauseDurationMs = 500;
    public const int MaxPauseDurationMs = 3000;

    // Cursor update interval (~50-60 Hz)
    public const int UpdateIntervalMs = 18;

    // Manual intervention detection
    public const int ManualPauseDurationMs = 5000;
    public const int ManualCheckIntervalMs = 100;
    public const int CursorDeviationTolerancePx = 4;

    // Target selection
    public const int MinTargetDistancePx = 80;
    public const int ScreenEdgeMarginPx = 12;
    public const int MaxTargetPickAttempts = 16;

    // Window dimensions (logical 96-DPI pixels)
    public const int WindowWidth = 240;
    public const int WindowHeight = 130;
    public const int WindowCornerRadius = 10;
    public const int ScreenPositionMargin = 16;

    // Global hotkeys
    public const int HotkeyStopId = 0x1001;
    public const int HotkeyQuitId = 0x1002;
}
