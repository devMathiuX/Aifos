using System.Drawing.Drawing2D;

namespace Aifos.App;

/// <summary>Controles que se adaptan al tema. Implementan esto para que <see cref="ThemeApplier"/> los actualice.</summary>
internal interface IThemedControl
{
    void ApplyTheme();
}

/// <summary>
/// Botón plano con esquinas redondeadas en el tema rosa (primario relleno o secundario con borde).
/// En el tema clásico se ve como un botón estándar de Windows.
/// </summary>
internal sealed class RoundedButton : Button, IThemedControl
{
    private bool _hover;
    private bool _pressed;

    public RoundedButton(string text, bool primary = true)
    {
        Text = text;
        Primary = primary;
        AutoSize = true;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
        ApplyTheme();
    }

    /// <summary>True: relleno rosa. False: fondo blanco con borde y texto rosa.</summary>
    public bool Primary { get; }

    public void ApplyTheme()
    {
        if (Theme.IsPink)
        {
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
            Padding = new Padding(10, 3, 10, 3);
            MinimumSize = new Size(0, 32);
        }
        else
        {
            FlatStyle = FlatStyle.Standard;
            UseVisualStyleBackColor = true;
            Cursor = Cursors.Default;
            Padding = Padding.Empty;
            MinimumSize = Size.Empty;
        }

        Invalidate();
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _hover = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hover = false;
        _pressed = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs mevent)
    {
        _pressed = mevent.Button == MouseButtons.Left;
        Invalidate();
        base.OnMouseDown(mevent);
    }

    protected override void OnMouseUp(MouseEventArgs mevent)
    {
        _pressed = false;
        Invalidate();
        base.OnMouseUp(mevent);
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        Invalidate();
        base.OnEnabledChanged(e);
    }

    protected override void OnPaint(PaintEventArgs pevent)
    {
        if (!Theme.IsPink)
        {
            base.OnPaint(pevent);
            return;
        }

        var g = pevent.Graphics;
        g.Clear(Parent?.BackColor ?? Theme.Window);
        var bounds = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        Color fill, border, text;
        if (Primary)
        {
            fill = !Enabled ? Theme.PrimaryDisabled : _pressed ? Theme.PrimaryPressed : _hover ? Theme.PrimaryHover : Theme.Primary;
            border = fill;
            text = Color.White;
        }
        else
        {
            fill = !Enabled ? Theme.Surface : _pressed ? Theme.Border : _hover ? Theme.Rail : Theme.Surface;
            border = Enabled ? Theme.Border : Theme.Rail;
            text = Enabled ? Theme.PrimaryPressed : Theme.Border;
        }

        Theme.FillRounded(g, bounds, Theme.Radius, fill, border);
        TextRenderer.DrawText(g, Text, Font, ClientRectangle, text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        if (Focused && ShowFocusCues)
        {
            var focus = RectangleF.Inflate(bounds, -3, -3);
            using var pen = new Pen(Primary ? Color.FromArgb(180, Color.White) : Theme.Primary) { DashStyle = DashStyle.Dot };

            using var path = Theme.RoundedRect(focus, Theme.Radius - 2);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.DrawPath(pen, path);
        }
    }
}

/// <summary>
/// Casilla que en el tema rosa se dibuja como un switch tipo píldora. En el clásico es un CheckBox normal.
/// </summary>
internal sealed class ToggleSwitch : CheckBox, IThemedControl
{
    private const int TrackWidth = 36;
    private const int TrackHeight = 20;
    private const int Gap = 8;

    public ToggleSwitch(string text)
    {
        Text = text;
        AutoSize = true;
        ApplyTheme();
    }

    public void ApplyTheme()
    {
        // CheckBox ya trae UserPaint y doble buffer: OnPaint decide si dibuja el switch o la casilla estándar.
        Cursor = Theme.IsPink ? Cursors.Hand : Cursors.Default;
        Padding = Theme.IsPink ? new Padding(0, 2, 0, 2) : Padding.Empty;
        PerformLayout();
        Invalidate();
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        if (!Theme.IsPink)
        {
            return base.GetPreferredSize(proposedSize);
        }

        var text = TextRenderer.MeasureText(Text, Font);
        return new Size(TrackWidth + Gap + text.Width + Padding.Horizontal, Math.Max(TrackHeight, text.Height) + Padding.Vertical);
    }

    protected override void OnCheckedChanged(EventArgs e)
    {
        Invalidate();
        base.OnCheckedChanged(e);
    }

    protected override void OnPaint(PaintEventArgs pevent)
    {
        if (!Theme.IsPink)
        {
            base.OnPaint(pevent);
            return;
        }

        var g = pevent.Graphics;
        g.Clear(Parent?.BackColor ?? Theme.Window);
        var track = new Rectangle(0, (Height - TrackHeight) / 2, TrackWidth, TrackHeight);
        Theme.DrawToggle(g, track, Checked, Enabled);
        var textBounds = new Rectangle(TrackWidth + Gap, 0, Width - TrackWidth - Gap, Height);
        TextRenderer.DrawText(g, Text, Font, textBounds, Enabled ? Theme.Text : Theme.TextSoft, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.SingleLine);
        if (Focused && ShowFocusCues)
        {
            ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(textBounds, 2, -2), Theme.Text, Parent?.BackColor ?? Theme.Window);
        }
    }
}

/// <summary>Panel tipo tarjeta: fondo claro, borde rosa redondeado y destellos en las esquinas (tema rosa).</summary>
internal sealed class CardPanel : Panel, IThemedControl
{
    public CardPanel()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        ApplyTheme();
    }

    public void ApplyTheme()
    {
        BackColor = Theme.IsPink ? Theme.SurfaceSoft : SystemColors.Control;
        Padding = Theme.IsPink ? new Padding(10) : Padding.Empty;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (!Theme.IsPink)
        {
            return;
        }

        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Theme.Window);
        Theme.FillRounded(g, new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), Theme.Radius + 4, Theme.SurfaceSoft, Theme.Border);
        Theme.DrawSparkle(g, new PointF(Width - 9, 9), 12, Theme.Border);
        Theme.DrawSparkle(g, new PointF(Width - 18, 4), 6, Theme.Border);
        Theme.DrawSparkle(g, new PointF(8, Height - 9), 10, Theme.Border);
    }
}

/// <summary>
/// Marco redondeado para un TextBox (tema rosa): el TextBox va sin borde y el marco dibuja uno rosa.
/// En el tema clásico se ve como el TextBox estándar.
/// </summary>
internal sealed class InputFrame : Panel, IThemedControl
{
    public InputFrame(TextBox inner)
    {
        Inner = inner;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        inner.Dock = DockStyle.Fill;
        Controls.Add(inner);
        inner.GotFocus += (_, _) => Invalidate();
        inner.LostFocus += (_, _) => Invalidate();
        ApplyTheme();
    }

    public TextBox Inner { get; }

    public void ApplyTheme()
    {
        if (Theme.IsPink)
        {
            Inner.BorderStyle = BorderStyle.None;
            Padding = new Padding(8, 6, 8, 5);
            Height = Inner.PreferredHeight + Padding.Vertical;
        }
        else
        {
            Inner.BorderStyle = BorderStyle.Fixed3D;
            Padding = Padding.Empty;
            Height = Inner.PreferredHeight;
        }

        Invalidate();
    }

    public override Size GetPreferredSize(Size proposedSize) =>
        new(Inner.Width + Padding.Horizontal, Inner.PreferredHeight + Padding.Vertical);

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (!Theme.IsPink)
        {
            return;
        }

        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Theme.Window);
        var border = Inner.Focused ? Theme.Primary : Theme.Border;
        Theme.FillRounded(g, new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), Theme.Radius, Theme.Surface, border);
    }
}

/// <summary>
/// Tema rosa: contador "− 6 +" con botones redondeados alrededor de un NumericUpDown sin flechas.
/// Se usa solo en el tema rosa; en el clásico va el NumericUpDown estándar.
/// </summary>
internal sealed class Stepper : FlowLayoutPanel
{
    /// <summary>Marca del NumericUpDown de un contador (su borde lo dibuja el contador).</summary>
    public const string StepperTag = "stepper";

    public Stepper(NumericUpDown number)
    {
        AutoSize = true;
        WrapContents = false;
        Margin = Padding.Empty;
        number.BorderStyle = BorderStyle.None;
        number.Tag = StepperTag;
        number.TextAlign = HorizontalAlignment.Center;
        number.Width = 44;
        number.Controls[0].Hide();
        number.Dock = DockStyle.Fill;

        var frame = new Panel { Width = 56, Height = 32, Padding = new Padding(6, 7, 6, 4), Margin = new Padding(4, 3, 4, 3) };
        frame.Paint += (_, e) =>
        {
            e.Graphics.Clear(BackColorOrWindow(frame.Parent));
            Theme.FillRounded(e.Graphics, new RectangleF(0.5f, 0.5f, frame.Width - 1.5f, frame.Height - 1.5f), Theme.Radius, Theme.Surface, number.Focused ? Theme.Primary : Theme.Border);
        };
        frame.Controls.Add(number);
        number.GotFocus += (_, _) => frame.Invalidate();
        number.LostFocus += (_, _) => frame.Invalidate();

        var minus = new RoundedButton("−", primary: false) { AutoSize = false, Size = new Size(32, 32), Margin = new Padding(0, 3, 0, 3), TabStop = false };
        var plus = new RoundedButton("+", primary: false) { AutoSize = false, Size = new Size(32, 32), Margin = new Padding(0, 3, 0, 3), TabStop = false };
        minus.Padding = Padding.Empty;
        plus.Padding = Padding.Empty;
        minus.Click += (_, _) => number.Value = Math.Max(number.Minimum, number.Value - 1);
        plus.Click += (_, _) => number.Value = Math.Min(number.Maximum, number.Value + 1);
        Controls.Add(minus);
        Controls.Add(frame);
        Controls.Add(plus);
    }

    private static Color BackColorOrWindow(Control? control) => control?.BackColor ?? Theme.Window;
}

/// <summary>
/// Opción tipo píldora (tema rosa): la elegida va rellena de rosa, las otras con borde.
/// En el tema clásico es un RadioButton normal.
/// </summary>
internal sealed class PillRadio : RadioButton, IThemedControl
{
    public PillRadio(string text)
    {
        Text = text;
        AutoSize = true;
        ApplyTheme();
    }

    public void ApplyTheme()
    {
        Cursor = Theme.IsPink ? Cursors.Hand : Cursors.Default;
        Margin = Theme.IsPink ? new Padding(0, 3, 6, 3) : new Padding(3);
        PerformLayout();
        Invalidate();
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        if (!Theme.IsPink)
        {
            return base.GetPreferredSize(proposedSize);
        }

        var text = TextRenderer.MeasureText(Text, Font);
        return new Size(text.Width + 28, 32);
    }

    protected override void OnCheckedChanged(EventArgs e)
    {
        Invalidate();
        base.OnCheckedChanged(e);
    }

    protected override void OnPaint(PaintEventArgs pevent)
    {
        if (!Theme.IsPink)
        {
            base.OnPaint(pevent);
            return;
        }

        var g = pevent.Graphics;
        g.Clear(Parent?.BackColor ?? Theme.Window);
        var bounds = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        if (Checked)
        {
            Theme.FillRounded(g, bounds, Height / 2f, Theme.Primary);
        }
        else
        {
            Theme.FillRounded(g, bounds, Height / 2f, Theme.Surface, Theme.Border);
        }

        TextRenderer.DrawText(g, Text, Font, ClientRectangle, Checked ? Color.White : Theme.PrimaryPressed, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        if (Focused && ShowFocusCues)
        {
            using var pen = new Pen(Checked ? Color.White : Theme.Primary) { DashStyle = DashStyle.Dot };
            using var path = Theme.RoundedRect(RectangleF.Inflate(bounds, -3, -3), (Height / 2f) - 3);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.DrawPath(pen, path);
        }
    }
}

/// <summary>Iconitos de menú dibujados con un símbolo de texto en rosa (sin archivos de imagen).</summary>
internal static class MenuGlyph
{
    private static readonly Dictionary<string, Bitmap> Cache = [];

    public static Bitmap Get(string glyph)
    {
        if (Cache.TryGetValue(glyph, out var cached))
        {
            return cached;
        }

        var bitmap = new Bitmap(16, 16);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            using var font = new Font("Segoe UI Symbol", 9f);
            using var brush = new SolidBrush(Theme.Primary);
            using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString(glyph, font, brush, new RectangleF(0, 0, 16, 16), format);
        }

        Cache[glyph] = bitmap;
        return bitmap;
    }
}
