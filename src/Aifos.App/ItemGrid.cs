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
    public const string ActionColumn = "Accion";
    public const string MoreColumn = "Mas";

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

        grid.ScrollBars = ScrollBars.Vertical;
        grid.Columns.Add(new DataGridViewTextBoxColumn { Name = NameColumn, HeaderText = "Nombre", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, MinimumWidth = 140, FillWeight = 100 });
        grid.Columns.Add(new DataGridViewTextBoxColumn { Name = VersionColumn, HeaderText = "Versión", Width = 100, ToolTipText = "Instalada / disponible" });
        grid.Columns.Add(new DataGridViewColumn(new StatusCell()) { Name = StatusColumn, HeaderText = "Estado", Width = 160, ReadOnly = true });
        grid.Columns.Add(new ProgressColumn { Name = ProgressColumn, HeaderText = "Progreso", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, MinimumWidth = 200, FillWeight = 160 });
        grid.Columns.Add(new DataGridViewCheckBoxColumn(threeState: false) { Name = AutoColumn, HeaderText = "Auto", Width = 58, CellTemplate = new ToggleCell(), ToolTipText = "Actualizar solo cuando haya una versión nueva" });
        grid.Columns.Add(Button(ActionColumn, 118));
        grid.Columns.Add(Button(MoreColumn, 46));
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
        var nameStyle = grid.Columns[NameColumn]!.DefaultCellStyle;
        nameStyle.Padding = pink ? new Padding(20, 0, 4, 0) : Padding.Empty;
        nameStyle.Font = pink ? Theme.BodyStrong : null;
        var versionStyle = grid.Columns[VersionColumn]!.DefaultCellStyle;
        versionStyle.ForeColor = pink ? Theme.TextSoft : Color.Empty;
        versionStyle.SelectionForeColor = pink ? Theme.TextSoft : Color.Empty;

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
        SetAction(row, PrimaryAction(status));
        row.Cells[MoreColumn].Value = "⋯";
        row.Cells[MoreColumn].ToolTipText = "Más opciones";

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

    /// <summary>Acción principal de una fila según su estado (la que va en el botón grande).</summary>
    public static RowAction PrimaryAction(ItemStatus status) => status switch
    {
        _ when UiText.IsBusy(status) => RowAction.Pause,
        ItemStatus.Pausado => RowAction.Resume,
        ItemStatus.Instalado => RowAction.OpenFolder,
        ItemStatus.ActualizacionDisponible => RowAction.Update,
        ItemStatus.Error or ItemStatus.SinEspacio => RowAction.Retry,
        _ => RowAction.Download,
    };

    public static string ActionText(RowAction action) => action switch
    {
        RowAction.Pause => "Pausar",
        RowAction.Resume => "Reanudar",
        RowAction.OpenFolder => "Abrir carpeta",
        RowAction.Update => "Actualizar",
        RowAction.Retry => "Reintentar",
        _ => "Descargar",
    };

    /// <summary>Pone la acción en el botón de la fila: rellena si avanza la descarga, con borde si no.</summary>
    public static void SetAction(DataGridViewRow row, RowAction action)
    {
        var cell = row.Cells[ActionColumn];
        cell.Value = ActionText(action);
        cell.Tag = action;
        if (cell is PillButtonCell pill)
        {
            pill.Primary = action is RowAction.Download or RowAction.Update or RowAction.Retry or RowAction.Resume;
        }
    }

    private static DataGridViewButtonColumn Button(string name, int width) => new()
    {
        CellTemplate = new PillButtonCell(),
        Name = name,
        HeaderText = string.Empty,
        Width = width,
        Resizable = DataGridViewTriState.False,
    };
}

/// <summary>Lo que hace el botón principal de una fila.</summary>
internal enum RowAction
{
    Download,
    Update,
    Retry,
    Pause,
    Resume,
    OpenFolder,
}

/// <summary>
/// Grilla con doble buffer. En el tema rosa cada fila se dibuja como una tarjeta blanca redondeada
/// y los encabezados como etiquetas rosadas.
/// </summary>
internal sealed class ItemGridView : DataGridView
{
    private const int CardInsetY = 4;
    private const int CardInsetX = 2;
    private int _hoverRow = -1;

    public ItemGridView()
    {
        DoubleBuffered = true;
    }

    /// <summary>Fila bajo el mouse (se resalta su tarjeta). -1 si ninguna.</summary>
    public int HoverRow => _hoverRow;

    protected override void OnCellMouseEnter(DataGridViewCellEventArgs e)
    {
        base.OnCellMouseEnter(e);
        SetHoverRow(e.RowIndex);
        var isButton = e.RowIndex >= 0 && e.ColumnIndex >= 0 && (Columns[e.ColumnIndex] is DataGridViewButtonColumn || Columns[e.ColumnIndex].Name == ItemGrid.AutoColumn);
        Cursor = isButton && Theme.IsPink ? Cursors.Hand : Cursors.Default;
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        SetHoverRow(-1);
        Cursor = Cursors.Default;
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
            var hover = e.RowIndex == _hoverRow;
            var card = new RectangleF(rowBounds.X + CardInsetX + 0.5f, rowBounds.Y + CardInsetY + 0.5f, rowBounds.Width - (CardInsetX * 2) - 1.5f, rowBounds.Height - (CardInsetY * 2) - 1);
            var border = selected ? Theme.Primary : hover ? Theme.ProgressStart : Theme.Border;
            Theme.FillRounded(e.Graphics, card, Theme.Radius, hover || selected ? Theme.SurfaceHover : Theme.Surface, border);

            // Franjita de color a la izquierda según el estado, para leer la lista de un vistazo.
            if (Rows[e.RowIndex].Cells[ItemGrid.StatusColumn].Tag is ItemStatus status)
            {
                var stripe = new RectangleF(card.X + 4, card.Y + 8, 4, card.Height - 16);
                Theme.FillRounded(e.Graphics, stripe, 2, StatusCell.StatusLook(status).Color);
            }

            e.PaintParts &= ~(DataGridViewPaintParts.Background | DataGridViewPaintParts.SelectionBackground | DataGridViewPaintParts.Border | DataGridViewPaintParts.Focus);
        }

        base.OnRowPrePaint(e);
    }

    protected override void OnCellPainting(DataGridViewCellPaintingEventArgs e)
    {
        if (Theme.IsPink && e.RowIndex == -1 && e.Graphics is not null)
        {
            PaintPinkHeader(e);
            e.Handled = true;
            return;
        }

        base.OnCellPainting(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (Rows.Count > 0)
        {
            return;
        }

        // Estado vacío: un mensajito en el medio en lugar de una lista en blanco.
        var area = new Rectangle(0, ColumnHeadersHeight, Width, Height - ColumnHeadersHeight);
        var title = Theme.IsPink ? "Todavía no hay nada por acá ♡" : "No hay ítems.";
        var hint = "Tocá \"Buscar actualizaciones\" o agregá un link.";
        var titleFont = Theme.IsPink ? Theme.Title : Font;
        var titleHeight = TextRenderer.MeasureText(title, titleFont).Height;
        var titleBounds = new Rectangle(area.X, area.Y + (area.Height / 2) - titleHeight, area.Width, titleHeight);
        var hintBounds = new Rectangle(area.X, titleBounds.Bottom + 4, area.Width, titleHeight);
        TextRenderer.DrawText(e.Graphics, title, titleFont, titleBounds, Theme.IsPink ? Theme.PrimaryPressed : SystemColors.GrayText, TextFormatFlags.HorizontalCenter);
        TextRenderer.DrawText(e.Graphics, hint, Font, hintBounds, Theme.IsPink ? Theme.TextSoft : SystemColors.GrayText, TextFormatFlags.HorizontalCenter);
    }

    protected override void OnRowsRemoved(DataGridViewRowsRemovedEventArgs e)
    {
        base.OnRowsRemoved(e);
        _hoverRow = -1;
        if (Rows.Count == 0)
        {
            Invalidate();
        }
    }

    protected override void OnRowsAdded(DataGridViewRowsAddedEventArgs e)
    {
        base.OnRowsAdded(e);
        if (Rows.Count == e.RowCount)
        {
            Invalidate();
        }
    }

    /// <summary>Encabezados: una sola banda rosada redondeada con los títulos en texto suave.</summary>
    private void PaintPinkHeader(DataGridViewCellPaintingEventArgs e)
    {
        var g = e.Graphics!;
        using (var bg = new SolidBrush(BackgroundColor))
        {
            g.FillRectangle(bg, e.CellBounds);
        }

        var width = Columns.GetColumnsWidth(DataGridViewElementStates.Visible) - HorizontalScrollingOffset;
        var band = new RectangleF(CardInsetX + 0.5f, e.CellBounds.Y + 6.5f, width - (CardInsetX * 2) - 1, e.CellBounds.Height - 12);
        var clip = g.Clip;
        g.SetClip(e.CellBounds);
        Theme.FillRounded(g, band, Theme.Radius, Theme.Rail);
        g.Clip = clip;

        var text = e.FormattedValue as string;
        if (!string.IsNullOrEmpty(text))
        {
            var textBounds = new Rectangle(e.CellBounds.X + 12, e.CellBounds.Y, e.CellBounds.Width - 14, e.CellBounds.Height);
            TextRenderer.DrawText(g, text, Theme.HeaderFont, textBounds, Theme.TextSoft, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
        }
    }

    private void SetHoverRow(int row)
    {
        if (row == _hoverRow)
        {
            return;
        }

        var old = _hoverRow;
        _hoverRow = row;
        if (old >= 0 && old < Rows.Count)
        {
            InvalidateRow(old);
        }

        if (row >= 0)
        {
            InvalidateRow(row);
        }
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
        var chipWidth = Math.Min(cellBounds.Width - 8, 5 + iconSize + 6 + textSize.Width + 12);
        var chip = new RectangleF(cellBounds.X + 4 + 0.5f, cellBounds.Y + ((cellBounds.Height - 26) / 2f), chipWidth, 26);
        Theme.FillRounded(graphics, chip, chip.Height / 2, Color.FromArgb(38, color));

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
