using Aifos.Core.Services;
using Aifos.Core.State;

namespace Aifos.App;

/// <summary>Arma la grilla de ítems y llena cada fila a partir de un <see cref="ItemView"/>.</summary>
internal static class ItemGrid
{
    public const string NameColumn = "Nombre";
    public const string VersionColumn = "Version";
    public const string StatusColumn = "Estado";
    public const string ProgressColumn = "Progreso";
    public const string AutoColumn = "Auto";
    public const string DownloadColumn = "Descargar";
    public const string PauseColumn = "Pausar";
    public const string CancelColumn = "Cancelar";
    public const string OpenColumn = "Abrir";

    /// <summary>Alto de cada fila en el tema rosa: tarjeta de 40 px + 8 px de separación.</summary>
    public const int PinkRowHeight = 48;

    public static DataGridView Create()
    {
        var grid = new ItemGridView
        {
            Dock = DockStyle.Fill,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            ReadOnly = true,
            RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
        };

        grid.Columns.Add(new DataGridViewTextBoxColumn { Name = NameColumn, HeaderText = "Nombre", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, MinimumWidth = 160 });
        grid.Columns.Add(new DataGridViewTextBoxColumn { Name = VersionColumn, HeaderText = "Versión", Width = 110, ToolTipText = "Instalada / disponible" });
        grid.Columns.Add(new DataGridViewColumn(new StatusCell()) { Name = StatusColumn, HeaderText = "Estado", Width = 165, ReadOnly = true });
        grid.Columns.Add(new ProgressColumn { Name = ProgressColumn, HeaderText = "Progreso", Width = 270 });
        grid.Columns.Add(new DataGridViewCheckBoxColumn(threeState: false) { Name = AutoColumn, HeaderText = "Auto", Width = 56, CellTemplate = new ToggleCell() });
        grid.Columns.Add(Button(DownloadColumn, "Descargar ahora", 124, primary: true));
        grid.Columns.Add(Button(PauseColumn, string.Empty, 86, primary: false));
        grid.Columns.Add(Button(CancelColumn, "Cancelar", 86, primary: false));
        grid.Columns.Add(Button(OpenColumn, "Abrir carpeta", 110, primary: false));
        ApplyTheme(grid);
        return grid;
    }

    /// <summary>Aplica los colores, fuentes y alturas del tema activo (también a las filas existentes).</summary>
    public static void ApplyTheme(DataGridView grid)
    {
        var pink = Theme.IsPink;
        grid.SuspendLayout();
        grid.BackgroundColor = pink ? Theme.SurfaceSoft : SystemColors.Window;
        grid.BorderStyle = pink ? BorderStyle.None : BorderStyle.FixedSingle;
        grid.CellBorderStyle = pink ? DataGridViewCellBorderStyle.None : DataGridViewCellBorderStyle.Single;
        grid.ColumnHeadersBorderStyle = pink ? DataGridViewHeaderBorderStyle.None : DataGridViewHeaderBorderStyle.Raised;
        grid.EnableHeadersVisualStyles = !pink;
        grid.GridColor = pink ? Theme.SurfaceSoft : SystemColors.ControlDark;
        grid.ColumnHeadersHeight = pink ? 40 : 24;

        var font = pink ? Theme.Body : Control.DefaultFont;
        grid.Font = font;
        grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            Font = font,
            BackColor = pink ? Theme.SurfaceSoft : SystemColors.Control,
            ForeColor = pink ? Theme.Text : SystemColors.WindowText,
            SelectionBackColor = pink ? Theme.SurfaceSoft : SystemColors.Highlight,
            SelectionForeColor = pink ? Theme.Text : SystemColors.HighlightText,
            Alignment = DataGridViewContentAlignment.MiddleLeft,
            Padding = pink ? new Padding(10, 0, 0, 0) : Padding.Empty,
            WrapMode = DataGridViewTriState.False,
        };
        grid.DefaultCellStyle = new DataGridViewCellStyle
        {
            Font = font,
            BackColor = pink ? Theme.Surface : SystemColors.Window,
            ForeColor = pink ? Theme.Text : SystemColors.ControlText,
            SelectionBackColor = pink ? Theme.Surface : SystemColors.Highlight,
            SelectionForeColor = pink ? Theme.Text : SystemColors.HighlightText,
            Alignment = DataGridViewContentAlignment.MiddleLeft,
            Padding = pink ? new Padding(6, 0, 4, 0) : Padding.Empty,
            WrapMode = DataGridViewTriState.False,
        };
        grid.Columns[NameColumn]!.DefaultCellStyle.Padding = pink ? new Padding(14, 0, 4, 0) : Padding.Empty;

        var height = pink ? PinkRowHeight : 22;
        grid.RowTemplate.Height = height;
        foreach (DataGridViewRow row in grid.Rows)
        {
            row.Height = height;
        }

        grid.ResumeLayout();
        grid.Invalidate();
    }

    public static void Fill(DataGridViewRow row, ItemView view)
    {
        var status = view.DisplayStatus;
        row.Cells[NameColumn].Value = view.IsUserLink ? $"{view.Item.Name} (link propio)" : view.Item.Name;
        row.Cells[NameColumn].ToolTipText = view.Item.Description ?? string.Empty;
        row.Cells[VersionColumn].Value = UiText.Versions(view);
        SetStatus(row, status);
        row.Cells[StatusColumn].ToolTipText = view.State.LastError ?? string.Empty;
        row.Cells[AutoColumn].Value = view.State.AutoUpdate;
        row.Cells[PauseColumn].Value = status == ItemStatus.Pausado ? "Reanudar" : "Pausar";

        if (!UiText.IsBusy(status))
        {
            row.Cells[ProgressColumn].Value = status switch
            {
                ItemStatus.Instalado => new ProgressValue(100, UiText.Done),
                ItemStatus.Error or ItemStatus.SinEspacio => new ProgressValue(null, view.State.LastError ?? string.Empty),
                _ => new ProgressValue(null, string.Empty),
            };
        }
    }

    /// <summary>Pone el texto del estado y guarda el estado en la celda (para dibujar su ícono).</summary>
    public static void SetStatus(DataGridViewRow row, ItemStatus status)
    {
        var cell = row.Cells[StatusColumn];
        cell.Value = UiText.Status(status);
        cell.Tag = status;
    }

    private static DataGridViewButtonColumn Button(string name, string text, int width, bool primary)
    {
        // La plantilla va primero: UseColumnTextForButtonValue se guarda en ella y se perdería al reemplazarla.
        var column = new DataGridViewButtonColumn { CellTemplate = new PillButtonCell { Primary = primary } };
        column.Name = name;
        column.HeaderText = string.Empty;
        column.Text = text;
        column.UseColumnTextForButtonValue = text.Length > 0;
        column.Width = width;
        return column;
    }
}

/// <summary>
/// Grilla con doble buffer. En el tema rosa cada fila se dibuja como una tarjeta blanca redondeada
/// y los encabezados como etiquetas rosadas.
/// </summary>
internal sealed class ItemGridView : DataGridView
{
    private const int CardInsetY = 4;
    private const int CardInsetX = 2;

    public ItemGridView()
    {
        DoubleBuffered = true;
    }

    protected override void OnRowPrePaint(DataGridViewRowPrePaintEventArgs e)
    {
        if (Theme.IsPink)
        {
            var width = Columns.GetColumnsWidth(DataGridViewElementStates.Visible) - HorizontalScrollingOffset;
            var rowBounds = new Rectangle(e.RowBounds.X, e.RowBounds.Y, Math.Min(width, e.RowBounds.Width), e.RowBounds.Height);
            using (var bg = new SolidBrush(BackgroundColor))
            {
                e.Graphics.FillRectangle(bg, e.RowBounds);
            }

            var selected = (e.State & DataGridViewElementStates.Selected) != 0;
            var card = new RectangleF(rowBounds.X + CardInsetX + 0.5f, rowBounds.Y + CardInsetY + 0.5f, rowBounds.Width - (CardInsetX * 2) - 1.5f, rowBounds.Height - (CardInsetY * 2) - 1);
            Theme.FillRounded(e.Graphics, card, Theme.Radius, Theme.Surface, selected ? Theme.Primary : Theme.Border);
            e.PaintParts &= ~(DataGridViewPaintParts.Background | DataGridViewPaintParts.SelectionBackground | DataGridViewPaintParts.Border | DataGridViewPaintParts.Focus);
        }

        base.OnRowPrePaint(e);
    }

    protected override void OnCellPainting(DataGridViewCellPaintingEventArgs e)
    {
        if (Theme.IsPink && e.RowIndex == -1 && e.Graphics is not null)
        {
            using (var bg = new SolidBrush(BackgroundColor))
            {
                e.Graphics.FillRectangle(bg, e.CellBounds);
            }

            var text = e.FormattedValue as string;
            if (!string.IsNullOrEmpty(text))
            {
                var chip = new RectangleF(e.CellBounds.X + 2 + 0.5f, e.CellBounds.Y + 4 + 0.5f, e.CellBounds.Width - 4 - 1, e.CellBounds.Height - 8 - 1);
                Theme.FillRounded(e.Graphics, chip, 6, Theme.Rail);
                var textBounds = Rectangle.Round(chip);
                textBounds.X += 10;
                textBounds.Width -= 12;
                TextRenderer.DrawText(e.Graphics, text, Theme.Body, textBounds, Theme.Text, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
            }

            e.Handled = true;
            return;
        }

        base.OnCellPainting(e);
    }
}

/// <summary>Celda de estado: en el tema rosa es una etiqueta redondeada con un ícono de color.</summary>
internal sealed class StatusCell : DataGridViewTextBoxCell
{
    protected override void Paint(Graphics graphics, Rectangle clipBounds, Rectangle cellBounds, int rowIndex, DataGridViewElementStates cellState, object? value, object? formattedValue, string? errorText, DataGridViewCellStyle cellStyle, DataGridViewAdvancedBorderStyle advancedBorderStyle, DataGridViewPaintParts paintParts)
    {
        if (!Theme.IsPink)
        {
            base.Paint(graphics, clipBounds, cellBounds, rowIndex, cellState, value, formattedValue, errorText, cellStyle, advancedBorderStyle, paintParts);
            return;
        }

        var text = formattedValue as string ?? string.Empty;
        if (text.Length == 0)
        {
            return;
        }

        var status = Tag is ItemStatus s ? s : ItemStatus.NoDescargado;
        var (color, glyph) = StatusLook(status);
        var textSize = TextRenderer.MeasureText(graphics, text, cellStyle.Font, Size.Empty, TextFormatFlags.NoPadding);
        const int iconSize = 18;
        var chipWidth = Math.Min(cellBounds.Width - 8, 6 + iconSize + 6 + textSize.Width + 10);
        var chip = new RectangleF(cellBounds.X + 4 + 0.5f, cellBounds.Y + ((cellBounds.Height - 26) / 2f), chipWidth, 26);
        Theme.FillRounded(graphics, chip, 6, Theme.Rail);

        var icon = new RectangleF(chip.X + 5, chip.Y + 4, iconSize, iconSize);
        var smoothing = graphics.SmoothingMode;
        graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using (var brush = new SolidBrush(color))
        {
            graphics.FillEllipse(brush, icon);
        }

        graphics.SmoothingMode = smoothing;
        TextRenderer.DrawText(graphics, glyph, Theme.Small, Rectangle.Round(icon), Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);

        var textBounds = Rectangle.Round(new RectangleF(icon.Right + 6, chip.Y, chip.Right - icon.Right - 8, chip.Height));
        TextRenderer.DrawText(graphics, text, cellStyle.Font, textBounds, Theme.Text, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
    }

    internal static (Color Color, string Glyph) StatusLook(ItemStatus status) => status switch
    {
        ItemStatus.Instalado => (Theme.Success, "✓"),
        ItemStatus.Descargando => (Theme.Primary, "↓"),
        ItemStatus.EnCola => (Theme.TextSoft, "…"),
        ItemStatus.Pausado => (Theme.Accent, "‖"),
        ItemStatus.Verificando => (Theme.Accent, "✧"),
        ItemStatus.Extrayendo => (Theme.Accent, "✿"),
        ItemStatus.ActualizacionDisponible => (Theme.Primary, "↑"),
        ItemStatus.Error or ItemStatus.SinEspacio => (Theme.Error, "!"),
        _ => (Theme.Border, "♡"),
    };
}

/// <summary>Celda "Auto": switch tipo píldora en el tema rosa; casilla normal en el clásico.</summary>
internal sealed class ToggleCell : DataGridViewCheckBoxCell
{
    protected override void Paint(Graphics graphics, Rectangle clipBounds, Rectangle cellBounds, int rowIndex, DataGridViewElementStates elementState, object? value, object? formattedValue, string? errorText, DataGridViewCellStyle cellStyle, DataGridViewAdvancedBorderStyle advancedBorderStyle, DataGridViewPaintParts paintParts)
    {
        if (!Theme.IsPink)
        {
            base.Paint(graphics, clipBounds, cellBounds, rowIndex, elementState, value, formattedValue, errorText, cellStyle, advancedBorderStyle, paintParts);
            return;
        }

        var on = value is true;
        var track = new Rectangle(cellBounds.X + ((cellBounds.Width - 36) / 2), cellBounds.Y + ((cellBounds.Height - 20) / 2), 36, 20);
        Theme.DrawToggle(graphics, track, on);
    }
}

/// <summary>Celda botón: en el tema rosa es una píldora (rellena si es la acción principal, con borde si no).</summary>
internal sealed class PillButtonCell : DataGridViewButtonCell
{
    public bool Primary { get; set; }

    public override object Clone()
    {
        var clone = (PillButtonCell)base.Clone();
        clone.Primary = Primary;
        return clone;
    }

    protected override void Paint(Graphics graphics, Rectangle clipBounds, Rectangle cellBounds, int rowIndex, DataGridViewElementStates elementState, object? value, object? formattedValue, string? errorText, DataGridViewCellStyle cellStyle, DataGridViewAdvancedBorderStyle advancedBorderStyle, DataGridViewPaintParts paintParts)
    {
        if (!Theme.IsPink)
        {
            base.Paint(graphics, clipBounds, cellBounds, rowIndex, elementState, value, formattedValue, errorText, cellStyle, advancedBorderStyle, paintParts);
            return;
        }

        var text = formattedValue as string ?? string.Empty;
        if (text.Length == 0)
        {
            return;
        }

        var pill = new RectangleF(cellBounds.X + 4 + 0.5f, cellBounds.Y + ((cellBounds.Height - 28) / 2f), cellBounds.Width - 8 - 1, 28);
        if (Primary)
        {
            Theme.FillRounded(graphics, pill, Theme.Radius, Theme.Primary);
        }
        else
        {
            Theme.FillRounded(graphics, pill, Theme.Radius, Theme.Surface, Theme.Border);
        }

        TextRenderer.DrawText(graphics, text, Theme.Small, Rectangle.Round(pill), Primary ? Color.White : Theme.PrimaryPressed, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
    }
}
