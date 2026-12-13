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

    public static DataGridView Create()
    {
        var grid = new DataGridView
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
            BackgroundColor = SystemColors.Window,
        };

        grid.Columns.Add(new DataGridViewTextBoxColumn { Name = NameColumn, HeaderText = "Nombre", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, MinimumWidth = 160 });
        grid.Columns.Add(new DataGridViewTextBoxColumn { Name = VersionColumn, HeaderText = "Instalada / disponible", Width = 140 });
        grid.Columns.Add(new DataGridViewTextBoxColumn { Name = StatusColumn, HeaderText = "Estado", Width = 160 });
        grid.Columns.Add(new ProgressColumn { Name = ProgressColumn, HeaderText = "Progreso", Width = 300 });
        grid.Columns.Add(new DataGridViewCheckBoxColumn { Name = AutoColumn, HeaderText = "Auto", Width = 45 });
        grid.Columns.Add(Button(DownloadColumn, "Descargar ahora", 115));
        grid.Columns.Add(Button(PauseColumn, string.Empty, 80));
        grid.Columns.Add(Button(CancelColumn, "Cancelar", 75));
        grid.Columns.Add(Button(OpenColumn, "Abrir carpeta", 95));
        return grid;
    }

    public static void Fill(DataGridViewRow row, ItemView view)
    {
        var status = view.DisplayStatus;
        row.Cells[NameColumn].Value = view.IsUserLink ? $"{view.Item.Name} (link propio)" : view.Item.Name;
        row.Cells[NameColumn].ToolTipText = view.Item.Description ?? string.Empty;
        row.Cells[VersionColumn].Value = UiText.Versions(view);
        row.Cells[StatusColumn].Value = UiText.Status(status);
        row.Cells[StatusColumn].ToolTipText = view.State.LastError ?? string.Empty;
        row.Cells[AutoColumn].Value = view.State.AutoUpdate;
        row.Cells[PauseColumn].Value = status == ItemStatus.Pausado ? "Reanudar" : "Pausar";

        if (!UiText.IsBusy(status))
        {
            row.Cells[ProgressColumn].Value = status switch
            {
                ItemStatus.Instalado => new ProgressValue(100, "Listo"),
                ItemStatus.Error or ItemStatus.SinEspacio => new ProgressValue(null, view.State.LastError ?? string.Empty),
                _ => new ProgressValue(null, string.Empty),
            };
        }
    }

    private static DataGridViewButtonColumn Button(string name, string text, int width) => new()
    {
        Name = name,
        HeaderText = string.Empty,
        Text = text,
        UseColumnTextForButtonValue = text.Length > 0,
        Width = width,
    };
}
