namespace Aifos.App;

/// <summary>Columna de DataGridView que dibuja una barra de progreso con un texto encima.</summary>
internal sealed class ProgressColumn : DataGridViewColumn
{
    public ProgressColumn()
        : base(new ProgressCell())
    {
        ReadOnly = true;
    }
}

/// <summary>
/// Celda de progreso. El valor es un <see cref="ProgressValue"/> (porcentaje 0-100 o null + texto).
/// </summary>
internal sealed class ProgressCell : DataGridViewTextBoxCell
{
    protected override void Paint(Graphics graphics, Rectangle clipBounds, Rectangle cellBounds, int rowIndex, DataGridViewElementStates cellState, object? value, object? formattedValue, string? errorText, DataGridViewCellStyle cellStyle, DataGridViewAdvancedBorderStyle advancedBorderStyle, DataGridViewPaintParts paintParts)
    {
        base.Paint(graphics, clipBounds, cellBounds, rowIndex, cellState, value, string.Empty, errorText, cellStyle, advancedBorderStyle, paintParts & ~DataGridViewPaintParts.ContentForeground);
        if (value is not ProgressValue progress)
        {
            return;
        }

        if (Theme.IsPink)
        {
            PaintPink(graphics, cellBounds, progress, cellStyle.Font ?? Theme.Body);
            return;
        }

        var bar = Rectangle.Inflate(cellBounds, -3, -4);
        bar.Width -= 1;
        if (progress.Percent is double percent)
        {
            var filled = bar with { Width = (int)(bar.Width * Math.Clamp(percent, 0, 100) / 100) };
            using var fill = new SolidBrush(Color.FromArgb(120, 190, 120));
            graphics.FillRectangle(fill, filled);
        }

        graphics.DrawRectangle(Pens.Silver, bar);
        TextRenderer.DrawText(graphics, progress.Text, cellStyle.Font, bar, Color.Black, TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis);
    }

    /// <summary>
    /// Tema rosa: barra redondeada de 8 px con el porcentaje a la derecha y el detalle chiquito abajo.
    /// Sin porcentaje (error, sin descargar) se muestra solo el texto.
    /// </summary>
    private static void PaintPink(Graphics graphics, Rectangle cellBounds, ProgressValue progress, Font font)
    {
        var inner = Rectangle.Inflate(cellBounds, -8, 0);
        if (progress.Percent is not double percent)
        {
            if (progress.Text.Length > 0)
            {
                TextRenderer.DrawText(graphics, progress.Text, Theme.Small, inner, Theme.Error, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
            }

            return;
        }

        const int percentWidth = 72;
        const int barHeight = 8;
        var hasDetail = progress.Text.Length > 0 && percent < 100;
        var barY = hasDetail ? cellBounds.Y + 12 : cellBounds.Y + ((cellBounds.Height - barHeight) / 2);
        var bar = new Rectangle(inner.X, barY, Math.Max(10, inner.Width - percentWidth), barHeight);
        Theme.DrawProgressBar(graphics, bar, percent);

        var label = percent >= 100 && progress.Text.Length > 0 ? progress.Text : $"{Math.Floor(Math.Clamp(percent, 0, 100))}%";
        var labelBounds = new Rectangle(bar.Right + 6, bar.Y - 6, inner.Right - bar.Right - 4, bar.Height + 12);
        TextRenderer.DrawText(graphics, label, percent >= 100 ? Theme.Small : font, labelBounds, Theme.Text, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);

        if (hasDetail)
        {
            var detail = new Rectangle(inner.X, bar.Bottom + 2, inner.Width, cellBounds.Bottom - bar.Bottom - 6);
            TextRenderer.DrawText(graphics, progress.Text, Theme.Small, detail, Theme.TextSoft, TextFormatFlags.Top | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
        }
    }
}

internal sealed record ProgressValue(double? Percent, string Text)
{
    public override string ToString() => Text;
}
