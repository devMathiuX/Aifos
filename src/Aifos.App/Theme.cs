using System.Drawing.Drawing2D;
using Aifos.Core.State;

namespace Aifos.App;

/// <summary>
/// Paleta y fuentes de la interfaz. Es el único lugar donde están los colores del tema rosa:
/// para cambiarlos alcanza con tocar esta clase.
/// </summary>
internal static class Theme
{
    /// <summary>Tema activo. Lo cambia la configuración; los controles lo leen al dibujarse.</summary>
    public static UiTheme Current { get; set; } = UiTheme.Rosa;

    public static bool IsPink => Current == UiTheme.Rosa;

    // Fondos y bordes.
    public static readonly Color Window = ColorTranslator.FromHtml("#FFF0F6");
    public static readonly Color Surface = ColorTranslator.FromHtml("#FFFFFF");
    public static readonly Color SurfaceSoft = ColorTranslator.FromHtml("#FFF7FB");
    public static readonly Color SurfaceHover = ColorTranslator.FromHtml("#FFFAFD");
    public static readonly Color Border = ColorTranslator.FromHtml("#F8BBD9");
    public static readonly Color Rail = ColorTranslator.FromHtml("#FCE7F3");

    // Primario (botones, barra de progreso) y acento lila.
    public static readonly Color Primary = ColorTranslator.FromHtml("#EC4899");
    public static readonly Color PrimaryHover = ColorTranslator.FromHtml("#DB2777");
    public static readonly Color PrimaryPressed = ColorTranslator.FromHtml("#BE185D");
    public static readonly Color PrimaryDisabled = ColorTranslator.FromHtml("#F9C6DE");
    public static readonly Color ProgressStart = ColorTranslator.FromHtml("#F472B6");
    public static readonly Color Accent = ColorTranslator.FromHtml("#C084FC");
    public static readonly Color ToggleOff = ColorTranslator.FromHtml("#F3D3E5");

    // Texto y estados.
    public static readonly Color Text = ColorTranslator.FromHtml("#4A1D3F");
    public static readonly Color TextSoft = ColorTranslator.FromHtml("#9D5C8A");
    public static readonly Color Error = ColorTranslator.FromHtml("#F43F5E");
    public static readonly Color Success = ColorTranslator.FromHtml("#34D399");

    public static readonly Font Body = new("Segoe UI", 10f);
    public static readonly Font BodyStrong = new("Segoe UI Semibold", 10f);
    public static readonly Font Title = new("Segoe UI Semibold", 12f);
    public static readonly Font Small = new("Segoe UI", 9f);
    public static readonly Font HeaderFont = new("Segoe UI Semibold", 9f);

    public const int Radius = 8;

    /// <summary>Color de texto de error según el tema.</summary>
    public static Color ErrorText => IsPink ? Error : Color.Firebrick;

    /// <summary>Camino de un rectángulo con esquinas redondeadas.</summary>
    public static GraphicsPath RoundedRect(RectangleF bounds, float radius)
    {
        var path = new GraphicsPath();
        var d = Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height));
        if (d <= 0)
        {
            path.AddRectangle(bounds);
            return path;
        }

        path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    /// <summary>Rellena (y opcionalmente bordea) un rectángulo redondeado con antialias.</summary>
    public static void FillRounded(Graphics g, RectangleF bounds, float radius, Color fill, Color? border = null)
    {
        var smoothing = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var path = RoundedRect(bounds, radius))
        {
            using var brush = new SolidBrush(fill);
            g.FillPath(brush, path);
            if (border is Color b)
            {
                using var pen = new Pen(b);
                g.DrawPath(pen, path);
            }
        }

        g.SmoothingMode = smoothing;
    }

    /// <summary>Barra de progreso: riel rosa claro y relleno degradé, con esquinas redondeadas.</summary>
    public static void DrawProgressBar(Graphics g, Rectangle bar, double? percent)
    {
        var radius = bar.Height / 2f;
        FillRounded(g, bar, radius, Rail);
        if (percent is not double p || p <= 0)
        {
            return;
        }

        var width = Math.Max(bar.Height, (int)Math.Round(bar.Width * Math.Clamp(p, 0, 100) / 100));
        var filled = bar with { Width = width };
        var smoothing = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var path = RoundedRect(filled, radius))
        using (var brush = new LinearGradientBrush(bar, ProgressStart, Primary, LinearGradientMode.Horizontal))
        {
            g.FillPath(brush, path);
        }

        g.SmoothingMode = smoothing;
    }

    /// <summary>Switch tipo píldora (lila cuando está activado).</summary>
    public static void DrawToggle(Graphics g, Rectangle bounds, bool on, bool enabled = true)
    {
        var track = on ? Accent : ToggleOff;
        if (!enabled)
        {
            track = Color.FromArgb(120, track);
        }

        FillRounded(g, bounds, bounds.Height / 2f, track);
        var knobSize = bounds.Height - 6;
        var knobX = on ? bounds.Right - knobSize - 3 : bounds.X + 3;
        var smoothing = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.FillEllipse(Brushes.White, knobX, bounds.Y + 3, knobSize, knobSize);
        g.SmoothingMode = smoothing;
    }

    /// <summary>Destellos ✦ chiquitos para las esquinas de las tarjetas.</summary>
    public static void DrawSparkle(Graphics g, PointF center, float size, Color color)
    {
        var smoothing = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var s = size / 2;
        var t = size / 8;
        PointF[] star =
        [
            new(center.X, center.Y - s), new(center.X + t, center.Y - t), new(center.X + s, center.Y),
            new(center.X + t, center.Y + t), new(center.X, center.Y + s), new(center.X - t, center.Y + t),
            new(center.X - s, center.Y), new(center.X - t, center.Y - t),
        ];
        using var brush = new SolidBrush(color);
        g.FillPolygon(brush, star);
        g.SmoothingMode = smoothing;
    }
}
