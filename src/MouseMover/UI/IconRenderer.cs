using System.Drawing;
using System.Drawing.Drawing2D;

namespace MouseMover.UI;

/// <summary>
/// Vector-drawn icons for the header, buttons, and status indicator.
/// </summary>
internal static class IconRenderer
{
    public static GraphicsPath CreateRoundedRectPath(RectangleF rect, float radius)
    {
        var path = new GraphicsPath();
        float diameter = radius * 2f;

        if (diameter <= 0f)
        {
            path.AddRectangle(rect);
            return path;
        }

        float w = Math.Min(diameter, rect.Width);
        float h = Math.Min(diameter, rect.Height);

        path.AddArc(rect.X, rect.Y, w, h, 180, 90);
        path.AddArc(rect.Right - w, rect.Y, w, h, 270, 90);
        path.AddArc(rect.Right - w, rect.Bottom - h, w, h, 0, 90);
        path.AddArc(rect.X, rect.Bottom - h, w, h, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static void DrawCursorLogo(Graphics g, RectangleF bounds, Color cursorColor, Color accentColor)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;

        float x = bounds.X;
        float y = bounds.Y;
        float w = bounds.Width;
        float h = bounds.Height;

        // Small green motion accent arc behind the cursor
        using (var accentPen = new Pen(accentColor, Math.Max(1.4f, w * 0.1f))
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        })
        {
            g.DrawArc(accentPen, x + w * 0.45f, y + h * 0.05f, w * 0.5f, h * 0.5f, -75, 110);
        }

        // Minimalist pointer arrow
        PointF[] arrow =
        [
            new(x + w * 0.14f, y + h * 0.12f),
            new(x + w * 0.18f, y + h * 0.86f),
            new(x + w * 0.40f, y + h * 0.63f),
            new(x + w * 0.72f, y + h * 0.58f)
        ];

        using var pen = new Pen(cursorColor, Math.Max(1.3f, w * 0.09f))
        {
            LineJoin = LineJoin.Round
        };
        g.DrawPolygon(pen, arrow);
    }

    public static void DrawPlayGlyph(Graphics g, RectangleF bounds, Color color)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float stroke = Math.Max(1.4f, bounds.Width * 0.09f);

        using var pen = new Pen(color, stroke);
        g.DrawEllipse(pen, bounds);

        float cx = bounds.X + bounds.Width * 0.52f;
        float cy = bounds.Y + bounds.Height * 0.5f;
        float r = bounds.Width * 0.22f;

        PointF[] triangle =
        [
            new(cx - r * 0.65f, cy - r * 0.9f),
            new(cx + r * 1.0f, cy),
            new(cx - r * 0.65f, cy + r * 0.9f)
        ];

        using var brush = new SolidBrush(color);
        g.FillPolygon(brush, triangle);
    }

    public static void DrawStopGlyph(Graphics g, RectangleF bounds, Color color)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float stroke = Math.Max(1.4f, bounds.Width * 0.09f);

        using var path = CreateRoundedRectPath(bounds, bounds.Width * 0.22f);
        using var pen = new Pen(color, stroke);
        g.DrawPath(pen, path);
    }

    public static void DrawCloseGlyph(Graphics g, RectangleF bounds, Color color)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var pen = new Pen(color, Math.Max(1.4f, bounds.Width * 0.14f))
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };

        g.DrawLine(pen, bounds.Left, bounds.Top, bounds.Right, bounds.Bottom);
        g.DrawLine(pen, bounds.Right, bounds.Top, bounds.Left, bounds.Bottom);
    }
}
