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
}

internal sealed record ProgressValue(double? Percent, string Text)
{
    public override string ToString() => Text;
}
