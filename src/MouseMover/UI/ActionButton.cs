using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace MouseMover.UI;

public enum ActionButtonKind
{
    Play,
    Stop
}

/// <summary>
/// Minimalist rounded vector button for PLAY and STOP actions.
/// </summary>
internal sealed class ActionButton : Control
{
    private bool _isHovered;
    private bool _isPressed;

    public ActionButtonKind Kind { get; set; }
    public Color ActiveBackColor { get; set; }
    public Color HoverBackColor { get; set; }
    public Color PressedBackColor { get; set; }
    public Color DisabledBackColor { get; set; }
    public Color ActiveForeColor { get; set; } = Color.White;
    public Color DisabledForeColor { get; set; } = Color.FromArgb(140, 145, 150);

    public ActionButton()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.UserPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw |
            ControlStyles.SupportsTransparentBackColor,
            true);

        BackColor = Color.Transparent;
        Cursor = Cursors.Hand;
        TabStop = false;
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        _isHovered = false;
        _isPressed = false;
        Cursor = Enabled ? Cursors.Hand : Cursors.Default;
        Invalidate();
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        if (Enabled)
        {
            _isHovered = true;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _isHovered = false;
        _isPressed = false;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (Enabled && e.Button == MouseButtons.Left)
        {
            _isPressed = true;
            Invalidate();
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (_isPressed)
        {
            _isPressed = false;
            Invalidate();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        Color bgColor = !Enabled
            ? DisabledBackColor
            : _isPressed
                ? PressedBackColor
                : _isHovered
                    ? HoverBackColor
                    : ActiveBackColor;

        Color fgColor = Enabled ? ActiveForeColor : DisabledForeColor;

        float scale = DeviceDpi / 96f;
        var rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
        float radius = 6f * scale;

        using (GraphicsPath path = IconRenderer.CreateRoundedRectPath(rect, radius))
        using (var bgBrush = new SolidBrush(bgColor))
        {
            g.FillPath(bgBrush, path);
        }

        float glyphSize = 15f * scale;
        float glyphX = (Width - glyphSize) / 2f;
        float glyphY = 7f * scale;
        var glyphRect = new RectangleF(glyphX, glyphY, glyphSize, glyphSize);

        if (Kind == ActionButtonKind.Play)
        {
            IconRenderer.DrawPlayGlyph(g, glyphRect, fgColor);
        }
        else
        {
            IconRenderer.DrawStopGlyph(g, glyphRect, fgColor);
        }

        var textRect = new RectangleF(0, glyphY + glyphSize + 2f * scale, Width, Height - (glyphY + glyphSize + 2f * scale));
        using var textBrush = new SolidBrush(fgColor);
        using var sf = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center
        };

        g.DrawString(Text, Font, textBrush, textRect, sf);
    }
}
