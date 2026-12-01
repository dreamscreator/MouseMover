using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using Microsoft.Win32;
using MouseMover.Config;
using MouseMover.Engine;
using MouseMover.Hotkeys;
using MouseMover.Interop;
using MouseMover.Monitors;
using MouseMover.State;

namespace MouseMover.UI;

/// <summary>
/// Minimalist floating control window for MouseMover.
/// </summary>
public sealed class MainForm : Form
{
    private static readonly Color BgColor = Color.FromArgb(30, 31, 34);
    private static readonly Color BorderColor = Color.FromArgb(52, 54, 60);
    private static readonly Color DividerColor = Color.FromArgb(46, 48, 53);
    private static readonly Color HeaderTextColor = Color.FromArgb(242, 243, 245);
    private static readonly Color StatusTextColor = Color.FromArgb(181, 186, 193);
    private static readonly Color AccentGreen = Color.FromArgb(46, 160, 67);

    private readonly StateManager _stateManager;
    private readonly CursorMoverEngine _engine;
    private readonly GlobalHotkeyService _hotkeyService;

    private readonly ActionButton _playButton;
    private readonly ActionButton _stopButton;
    private readonly Panel _headerPanel;
    private readonly Button _closeButton;

    private bool _hotkeyAvailable;
    private AppState _uiState = AppState.Stopped;
    private bool _closeHovered;

    public MainForm(
        StateManager stateManager,
        CursorMoverEngine engine,
        GlobalHotkeyService hotkeyService)
    {
        _stateManager = stateManager ?? throw new ArgumentNullException(nameof(stateManager));
        _engine = engine ?? throw new ArgumentNullException(nameof(engine));
        _hotkeyService = hotkeyService ?? throw new ArgumentNullException(nameof(hotkeyService));

        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.UserPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw,
            true);

        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = true;
        TopMost = true;
        BackColor = BgColor;
        Text = "MouseMover";
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(MotionConfig.WindowWidth, MotionConfig.WindowHeight);

        try
        {
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        }
        catch
        {
            // Fallback gracefully if icon extraction is unavailable.
        }

        _headerPanel = new Panel
        {
            Location = new Point(0, 0),
            Size = new Size(MotionConfig.WindowWidth, 34),
            BackColor = Color.Transparent,
            Cursor = Cursors.SizeAll
        };
        _headerPanel.MouseDown += Header_MouseDown;
        _headerPanel.Paint += HeaderPanel_Paint;

        _closeButton = new Button
        {
            FlatStyle = FlatStyle.Flat,
            Size = new Size(28, 26),
            Location = new Point(MotionConfig.WindowWidth - 34, 4),
            BackColor = Color.Transparent,
            TabStop = false,
            Cursor = Cursors.Hand,
            AccessibleName = "Cerrar"
        };
        _closeButton.FlatAppearance.BorderSize = 0;
        _closeButton.FlatAppearance.MouseOverBackColor = Color.Transparent;
        _closeButton.FlatAppearance.MouseDownBackColor = Color.Transparent;
        _closeButton.MouseEnter += (_, _) => { _closeHovered = true; _closeButton.Invalidate(); };
        _closeButton.MouseLeave += (_, _) => { _closeHovered = false; _closeButton.Invalidate(); };
        _closeButton.Paint += CloseButton_Paint;
        _closeButton.Click += (_, _) => Close();
        _headerPanel.Controls.Add(_closeButton);

        _playButton = new ActionButton
        {
            Kind = ActionButtonKind.Play,
            Text = "PLAY",
            Font = new Font("Segoe UI", 8.25f, FontStyle.Bold),
            Size = new Size(76, 46),
            Location = new Point(38, 46),
            ActiveBackColor = Color.FromArgb(30, 142, 62),
            HoverBackColor = Color.FromArgb(40, 160, 74),
            PressedBackColor = Color.FromArgb(24, 114, 50),
            DisabledBackColor = Color.FromArgb(28, 56, 38),
            DisabledForeColor = Color.FromArgb(110, 142, 120)
        };
        _playButton.Click += PlayButton_Click;

        _stopButton = new ActionButton
        {
            Kind = ActionButtonKind.Stop,
            Text = "STOP",
            Font = new Font("Segoe UI", 8.25f, FontStyle.Bold),
            Size = new Size(76, 46),
            Location = new Point(126, 46),
            ActiveBackColor = Color.FromArgb(201, 59, 59),
            HoverBackColor = Color.FromArgb(220, 76, 76),
            PressedBackColor = Color.FromArgb(168, 46, 46),
            DisabledBackColor = Color.FromArgb(66, 36, 38),
            DisabledForeColor = Color.FromArgb(148, 108, 110)
        };
        _stopButton.Click += StopButton_Click;

        Controls.Add(_headerPanel);
        Controls.Add(_playButton);
        Controls.Add(_stopButton);

        _stateManager.StateChanged += StateManager_StateChanged;
        _engine.EngineError += Engine_EngineError;
        _hotkeyService.StopRequested += HotkeyService_StopRequested;
        _hotkeyService.QuitRequested += HotkeyService_QuitRequested;
        SystemEvents.DisplaySettingsChanged += SystemEvents_DisplaySettingsChanged;
    }

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams cp = base.CreateParams;
            // WS_EX_TOPMOST ensures topmost without stealing focus on state changes
            cp.ExStyle |= 0x00000008;
            return cp;
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);

        int preference = NativeMethods.DWMWCP_ROUND;
        _ = NativeMethods.DwmSetWindowAttribute(
            Handle,
            NativeMethods.DWMWA_WINDOW_CORNER_PREFERENCE,
            ref preference,
            sizeof(int));

        UpdateRoundedRegion();
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);

        PositionAtBottomRight();

        _hotkeyAvailable = _hotkeyService.RegisterAll();
        UpdateUiForState(_stateManager.CurrentState);

        if (!_hotkeyAvailable)
        {
            BeginInvoke(() =>
            {
                MessageBox.Show(
                    this,
                    "No se pudo registrar el atajo global de emergencia (Ctrl + Alt + S).\n\n" +
                    "Por seguridad, el movimiento automático permanecerá deshabilitado hasta que el atajo esté disponible.",
                    "MouseMover - Atajo de emergencia",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            });
        }
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        if (IsHandleCreated)
        {
            UpdateRoundedRegion();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        float scale = DeviceDpi / 96f;
        float radius = MotionConfig.WindowCornerRadius * scale;

        using (GraphicsPath borderPath = IconRenderer.CreateRoundedRectPath(
            new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f),
            radius))
        using (var borderPen = new Pen(BorderColor, 1f))
        {
            g.DrawPath(borderPen, borderPath);
        }

        // Divider below header
        int dividerY = _headerPanel.Bottom;
        using (var dividerPen = new Pen(DividerColor, 1f))
        {
            g.DrawLine(dividerPen, 12f * scale, dividerY, Width - 12f * scale, dividerY);
        }

        DrawStatusFooter(g, scale);
    }

    private void DrawStatusFooter(Graphics g, float scale)
    {
        (Color dotColor, string statusText) = !_hotkeyAvailable
            ? (Color.FromArgb(210, 153, 34), "Atajo Ctrl+Alt+S no disponible")
            : _uiState switch
            {
                AppState.Running => (Color.FromArgb(63, 185, 80), "En ejecución"),
                AppState.Paused => (Color.FromArgb(210, 153, 34), "Pausado"),
                _ => (Color.FromArgb(142, 146, 151), "Detenido")
            };

        using var statusFont = new Font("Segoe UI", 8.25f, FontStyle.Regular);
        SizeF textSize = g.MeasureString(statusText, statusFont);

        float dotSize = 7f * scale;
        float gap = 6f * scale;
        float totalWidth = dotSize + gap + textSize.Width;

        float startX = (Width - totalWidth) / 2f;
        float footerTop = _playButton.Bottom + 6f * scale;
        float footerHeight = Height - footerTop - 4f * scale;
        float centerY = footerTop + footerHeight / 2f;

        using (var dotBrush = new SolidBrush(dotColor))
        {
            g.FillEllipse(dotBrush, startX, centerY - dotSize / 2f, dotSize, dotSize);
        }

        using var textBrush = new SolidBrush(StatusTextColor);
        g.DrawString(statusText, statusFont, textBrush, startX + dotSize + gap, centerY - textSize.Height / 2f);
    }

    private void HeaderPanel_Paint(object? sender, PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        float scale = DeviceDpi / 96f;
        float iconSize = 14f * scale;
        float iconX = 12f * scale;
        float iconY = (_headerPanel.Height - iconSize) / 2f;

        IconRenderer.DrawCursorLogo(
            g,
            new RectangleF(iconX, iconY, iconSize, iconSize),
            HeaderTextColor,
            AccentGreen);

        using var titleFont = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        using var titleBrush = new SolidBrush(HeaderTextColor);
        float textX = iconX + iconSize + 7f * scale;
        SizeF titleSize = g.MeasureString("MouseMover", titleFont);
        g.DrawString("MouseMover", titleFont, titleBrush, textX, (_headerPanel.Height - titleSize.Height) / 2f);
    }

    private void CloseButton_Paint(object? sender, PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        float scale = DeviceDpi / 96f;
        if (_closeHovered)
        {
            using var hoverBrush = new SolidBrush(Color.FromArgb(60, 255, 255, 255));
            using var path = IconRenderer.CreateRoundedRectPath(
                new RectangleF(2, 2, _closeButton.Width - 4, _closeButton.Height - 4),
                4f * scale);
            g.FillPath(hoverBrush, path);
        }

        float size = 8.5f * scale;
        float x = (_closeButton.Width - size) / 2f;
        float y = (_closeButton.Height - size) / 2f;
        Color glyphColor = _closeHovered ? Color.White : Color.FromArgb(181, 186, 193);

        IconRenderer.DrawCloseGlyph(g, new RectangleF(x, y, size, size), glyphColor);
    }

    private void Header_MouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            NativeMethods.ReleaseCapture();
            NativeMethods.SendMessage(Handle, NativeMethods.WM_NCLBUTTONDOWN, NativeMethods.HT_CAPTION, 0);
            EnsureVisibleOnMonitors();
        }
    }

    private void PlayButton_Click(object? sender, EventArgs e)
    {
        if (!_hotkeyAvailable)
        {
            return;
        }

        _engine.Start();
    }

    private void StopButton_Click(object? sender, EventArgs e)
    {
        _engine.Stop();
    }

    private void StateManager_StateChanged(object? sender, AppState nextState)
    {
        if (IsDisposed || !IsHandleCreated)
        {
            return;
        }

        if (InvokeRequired)
        {
            BeginInvoke(() => UpdateUiForState(nextState));
        }
        else
        {
            UpdateUiForState(nextState);
        }
    }

    private void UpdateUiForState(AppState state)
    {
        _uiState = state;
        bool isActive = state == AppState.Running || state == AppState.Paused;

        _playButton.Enabled = _hotkeyAvailable && !isActive;
        _stopButton.Enabled = isActive;

        Invalidate();
    }

    private void HotkeyService_StopRequested(object? sender, EventArgs e)
    {
        _engine.Stop();
    }

    private void HotkeyService_QuitRequested(object? sender, EventArgs e)
    {
        _engine.Stop();
        Close();
    }

    private void Engine_EngineError(object? sender, Exception ex)
    {
        if (IsDisposed || !IsHandleCreated)
        {
            return;
        }

        BeginInvoke(() =>
        {
            MessageBox.Show(
                this,
                $"El motor de movimiento se detuvo por un error inesperado:\n{ex.Message}",
                "MouseMover - Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        });
    }

    private void SystemEvents_DisplaySettingsChanged(object? sender, EventArgs e)
    {
        if (!IsDisposed && IsHandleCreated)
        {
            BeginInvoke(EnsureVisibleOnMonitors);
        }
    }

    private void PositionAtBottomRight()
    {
        Screen primary = Screen.PrimaryScreen ?? Screen.AllScreens[0];
        Rectangle workArea = primary.WorkingArea;
        int margin = (int)Math.Round(MotionConfig.ScreenPositionMargin * (DeviceDpi / 96f));

        Location = new Point(
            workArea.Right - Width - margin,
            workArea.Bottom - Height - margin);
    }

    private void EnsureVisibleOnMonitors()
    {
        Point clamped = MonitorService.ClampWindowToMonitors(Bounds);
        if (clamped != Location)
        {
            Location = clamped;
        }
    }

    private void UpdateRoundedRegion()
    {
        float scale = DeviceDpi / 96f;
        using GraphicsPath path = IconRenderer.CreateRoundedRectPath(
            new RectangleF(0, 0, Width, Height),
            MotionConfig.WindowCornerRadius * scale);
        Region?.Dispose();
        Region = new Region(path);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _engine.Stop();
        base.OnFormClosing(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _stateManager.StateChanged -= StateManager_StateChanged;
            _engine.EngineError -= Engine_EngineError;
            _hotkeyService.StopRequested -= HotkeyService_StopRequested;
            _hotkeyService.QuitRequested -= HotkeyService_QuitRequested;
            SystemEvents.DisplaySettingsChanged -= SystemEvents_DisplaySettingsChanged;

            _engine.Dispose();
            _hotkeyService.Dispose();
        }

        base.Dispose(disposing);
    }
}
