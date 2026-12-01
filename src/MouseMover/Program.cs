using MouseMover.Engine;
using MouseMover.Hotkeys;
using MouseMover.Monitors;
using MouseMover.State;
using MouseMover.UI;

namespace MouseMover;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        var stateManager = new StateManager();
        var monitorService = new MonitorService();
        var targetSelector = new TargetSelector(monitorService);
        var cursorController = new Win32CursorController();
        var engine = new CursorMoverEngine(stateManager, targetSelector, cursorController);
        var hotkeyService = new GlobalHotkeyService();

        using var mainForm = new MainForm(stateManager, engine, hotkeyService);
        Application.Run(mainForm);
    }
}
