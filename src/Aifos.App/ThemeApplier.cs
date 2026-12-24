namespace Aifos.App;

/// <summary>Aplica el tema activo a una ventana (o menú) y a todos sus controles.</summary>
internal static class ThemeApplier
{
    /// <summary>Marca para etiquetas de error: se pintan con el color de error del tema.</summary>
    public const string ErrorTag = "error";

    private static readonly Lazy<PinkToolStripRenderer> PinkRenderer = new(() => new PinkToolStripRenderer());

    public static void Apply(Form form)
    {
        form.BackColor = Theme.IsPink ? Theme.Window : SystemColors.Control;
        form.ForeColor = Theme.IsPink ? Theme.Text : SystemColors.ControlText;
        form.Font = Theme.IsPink ? Theme.Body : Control.DefaultFont;
        WindowChrome.Apply(form);
        ApplyChildren(form);
    }

    public static void Apply(ToolStrip strip)
    {
        if (Theme.IsPink)
        {
            strip.Renderer = PinkRenderer.Value;
            strip.Font = Theme.Body;
            strip.ForeColor = Theme.Text;
        }
        else
        {
            strip.RenderMode = ToolStripRenderMode.ManagerRenderMode;
            strip.ResetFont();
            strip.ResetForeColor();
        }

        // Ítems con un símbolo en Tag: en el tema rosa llevan ese iconito.
        foreach (ToolStripItem item in strip.Items)
        {
            if (item.Tag is string glyph)
            {
                item.Image = Theme.IsPink ? MenuGlyph.Get(glyph) : null;
            }
        }

        if (strip is not ContextMenuStrip)
        {
            strip.BackColor = Theme.IsPink ? Theme.Window : SystemColors.Control;
        }
    }

    private static void ApplyChildren(Control parent)
    {
        foreach (Control control in parent.Controls)
        {
            ApplyOne(control);
            if (control is not DataGridView)
            {
                ApplyChildren(control);
            }
        }
    }

    private static void ApplyOne(Control control)
    {
        var pink = Theme.IsPink;
        switch (control)
        {
            case IThemedControl themed:
                themed.ApplyTheme();
                break;
            case DataGridView grid:
                ItemGrid.ApplyTheme(grid);
                break;
            case ToolStrip strip:
                Apply(strip);
                break;
            case TextBox text:
                text.BackColor = pink ? Theme.Surface : SystemColors.Window;
                text.ForeColor = pink ? Theme.Text : SystemColors.WindowText;
                break;
            case NumericUpDown number:
                if (!Equals(number.Tag, Stepper.StepperTag))
                {
                    number.BorderStyle = pink ? BorderStyle.FixedSingle : BorderStyle.Fixed3D;
                }

                number.BackColor = pink ? Theme.Surface : SystemColors.Window;
                number.ForeColor = pink ? Theme.Text : SystemColors.WindowText;
                break;
            case ComboBox combo:
                combo.FlatStyle = pink ? FlatStyle.Flat : FlatStyle.Standard;
                combo.BackColor = pink ? Theme.Surface : SystemColors.Window;
                combo.ForeColor = pink ? Theme.Text : SystemColors.WindowText;
                break;
            case Label label when Equals(label.Tag, ErrorTag):
                label.ForeColor = Theme.ErrorText;
                break;
        }
    }
}

/// <summary>Dibuja menús y barras en rosa: fondo blanco, borde rosa y resaltado redondeado.</summary>
internal sealed class PinkToolStripRenderer : ToolStripProfessionalRenderer
{
    public PinkToolStripRenderer()
        : base(new PinkColorTable())
    {
        RoundedEdges = false;
    }

    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
    {
        var color = e.ToolStrip is ToolStripDropDown ? Theme.Surface : Theme.Window;
        using var brush = new SolidBrush(color);
        e.Graphics.FillRectangle(brush, e.AffectedBounds);
    }

    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
    {
        if (e.ToolStrip is ToolStripDropDown)
        {
            using var pen = new Pen(Theme.Border);
            var r = e.AffectedBounds;
            e.Graphics.DrawRectangle(pen, r.X, r.Y, r.Width - 1, r.Height - 1);
        }
        else if (e.ToolStrip is StatusStrip)
        {
            using var pen = new Pen(Theme.Border);
            e.Graphics.DrawLine(pen, 0, 0, e.ToolStrip.Width, 0);
        }
    }

    protected override void OnRenderImageMargin(ToolStripRenderEventArgs e)
    {
        using var brush = new SolidBrush(Theme.Surface);
        e.Graphics.FillRectangle(brush, e.AffectedBounds);
    }

    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
    {
        if (!e.Item.Selected || !e.Item.Enabled)
        {
            return;
        }

        var r = new RectangleF(3, 1, e.Item.Width - 6, e.Item.Height - 2);
        Theme.FillRounded(e.Graphics, r, 6, Theme.Rail);
    }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        e.TextColor = !e.Item.Enabled ? Theme.Border : e.Item.Selected ? Theme.PrimaryPressed : Theme.Text;
        base.OnRenderItemText(e);
    }

    protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
    {
        using var pen = new Pen(Theme.Rail);
        var y = e.Item.Height / 2;
        e.Graphics.DrawLine(pen, 10, y, e.Item.Width - 10, y);
    }
}

internal sealed class PinkColorTable : ProfessionalColorTable
{
    public override Color MenuBorder => Theme.Border;
    public override Color MenuItemBorder => Theme.Rail;
    public override Color MenuItemSelected => Theme.Rail;
    public override Color ToolStripDropDownBackground => Theme.Surface;
    public override Color ImageMarginGradientBegin => Theme.Surface;
    public override Color ImageMarginGradientMiddle => Theme.Surface;
    public override Color ImageMarginGradientEnd => Theme.Surface;
    public override Color SeparatorDark => Theme.Rail;
    public override Color SeparatorLight => Theme.Surface;
    public override Color StatusStripGradientBegin => Theme.Window;
    public override Color StatusStripGradientEnd => Theme.Window;
}
