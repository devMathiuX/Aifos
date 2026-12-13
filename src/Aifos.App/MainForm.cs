using Aifos.Core.Download;
using Aifos.Core.Services;
using Aifos.Core.State;
using Aifos.Core.Storage;

namespace Aifos.App;

/// <summary>
/// Ventana principal: lista de ítems con estado, progreso, toggle "Auto" y acciones.
/// Cerrarla solo la oculta (la app sigue en la bandeja).
/// </summary>
internal sealed class MainForm : Form
{
    private readonly AifosController _controller;
    private readonly DataGridView _grid = ItemGrid.Create();
    private readonly ToolStripStatusLabel _statusLabel = new() { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
    private readonly ToolStripButton _removeLinkButton = new("Eliminar link") { Enabled = false };

    public MainForm(AifosController controller)
    {
        _controller = controller;
        Text = "Aifos";
        Width = 1100;
        Height = 520;
        MinimumSize = new Size(800, 300);
        StartPosition = FormStartPosition.CenterScreen;
        Icon = AppIcon.Get();

        var toolbar = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden };
        toolbar.Items.Add(new ToolStripButton("Buscar actualizaciones", null, async (_, _) => await CheckForUpdatesAsync()));
        toolbar.Items.Add(new ToolStripSeparator());
        toolbar.Items.Add(new ToolStripButton("Agregar link", null, (_, _) => AddLink()));
        toolbar.Items.Add(_removeLinkButton);
        toolbar.Items.Add(new ToolStripSeparator());
        toolbar.Items.Add(new ToolStripButton("Configuración", null, (_, _) => OpenSettings()));
        _removeLinkButton.Click += (_, _) => RemoveSelectedLink();

        var status = new StatusStrip();
        status.Items.Add(_statusLabel);

        Controls.Add(_grid);
        Controls.Add(toolbar);
        Controls.Add(status);

        _grid.CellContentClick += OnCellContentClick;
        _grid.SelectionChanged += (_, _) => _removeLinkButton.Enabled = SelectedView()?.IsUserLink == true;

        _controller.ItemsChanged += (_, _) => OnUi(RebuildRows);
        _controller.StateChanged += (_, state) => OnUi(() => UpdateRow(state.Id));
        _controller.ProgressChanged += (_, progress) => OnUi(() => UpdateProgress(progress));
        RebuildRows();
    }

    /// <summary>Muestra la ventana y la trae al frente.</summary>
    public void ShowAndActivate()
    {
        Show();
        if (WindowState == FormWindowState.Minimized)
        {
            WindowState = FormWindowState.Normal;
        }

        Activate();
    }

    public async Task CheckForUpdatesAsync()
    {
        _statusLabel.Text = "Buscando actualizaciones...";
        var result = await _controller.CheckForUpdatesAsync(CancellationToken.None);
        _statusLabel.Text = result switch
        {
            null => "Ya se está buscando actualizaciones.",
            { RemoteSucceeded: true } => $"Lista actualizada: {DateTime.Now:HH:mm}.",
            _ => $"No se pudo actualizar la lista (se usa la última guardada). {_controller.LastManifestError}",
        };
    }

    public void OpenSettings()
    {
        using var form = new SettingsForm(_controller.Settings);
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            _controller.SaveSettings(form.Result);
            SettingsSaved?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Se dispara después de guardar la configuración (para aplicar inicio con Windows, intervalo, etc.).</summary>
    public event EventHandler? SettingsSaved;

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            Hide();
            return;
        }

        base.OnFormClosing(e);
    }

    private void OnUi(Action action)
    {
        if (IsDisposed || !IsHandleCreated)
        {
            return;
        }

        BeginInvoke(action);
    }

    private void RebuildRows()
    {
        _grid.Rows.Clear();
        foreach (var view in _controller.GetItems())
        {
            var index = _grid.Rows.Add();
            _grid.Rows[index].Tag = view.Item.Id;
            ItemGrid.Fill(_grid.Rows[index], view);
        }

        _statusLabel.Text = _grid.Rows.Count == 0
            ? "No hay ítems. Tocá \"Buscar actualizaciones\" o agregá un link."
            : $"{_grid.Rows.Count} ítems.";
    }

    private void UpdateRow(string id)
    {
        var row = FindRow(id);
        var view = _controller.GetItems().FirstOrDefault(v => v.Item.Id == id);
        if (row is null || view is null)
        {
            RebuildRows();
            return;
        }

        ItemGrid.Fill(row, view);
    }

    private void UpdateProgress(ItemProgress progress)
    {
        var row = FindRow(progress.ItemId);
        if (row is not null)
        {
            row.Cells[ItemGrid.ProgressColumn].Value = new ProgressValue(progress.Percent, UiText.Progress(progress));
            row.Cells[ItemGrid.StatusColumn].Value = UiText.Status(progress.Status);
        }
    }

    private DataGridViewRow? FindRow(string id) =>
        _grid.Rows.Cast<DataGridViewRow>().FirstOrDefault(r => (string?)r.Tag == id);

    private ItemView? SelectedView()
    {
        var id = _grid.CurrentRow?.Tag as string;
        return id is null ? null : _controller.GetItems().FirstOrDefault(v => v.Item.Id == id);
    }

    private void OnCellContentClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0 || _grid.Rows[e.RowIndex].Tag is not string id)
        {
            return;
        }

        var view = _controller.GetItems().FirstOrDefault(v => v.Item.Id == id);
        if (view is null)
        {
            return;
        }

        switch (_grid.Columns[e.ColumnIndex].Name)
        {
            case ItemGrid.AutoColumn:
                _controller.SetAutoUpdate(id, !view.State.AutoUpdate);
                break;
            case ItemGrid.DownloadColumn:
                DownloadNow(view);
                break;
            case ItemGrid.PauseColumn when view.State.Status == ItemStatus.Pausado:
                DownloadNow(view);
                break;
            case ItemGrid.PauseColumn when UiText.IsBusy(view.State.Status):
                _controller.Pause(id);
                break;
            case ItemGrid.CancelColumn when UiText.IsBusy(view.State.Status) || view.State.Status == ItemStatus.Pausado:
                _controller.Cancel(id);
                break;
            case ItemGrid.OpenColumn:
                OpenFolder(view);
                break;
        }
    }

    private void DownloadNow(ItemView view)
    {
        if (string.IsNullOrWhiteSpace(_controller.Settings.DownloadFolder))
        {
            MessageBox.Show(this, "Primero elegí la carpeta de descargas.", "Aifos", MessageBoxButtons.OK, MessageBoxIcon.Information);
            OpenSettings();
            if (string.IsNullOrWhiteSpace(_controller.Settings.DownloadFolder))
            {
                return;
            }
        }

        _controller.DownloadNow(view.Item.Id);
    }

    private void OpenFolder(ItemView view)
    {
        var baseFolder = _controller.Settings.DownloadFolder;
        if (string.IsNullOrWhiteSpace(baseFolder))
        {
            return;
        }

        var folder = new ItemLayout(baseFolder, view.Item).DestinationFolder;
        if (!Directory.Exists(folder))
        {
            folder = baseFolder;
            Directory.CreateDirectory(folder);
        }

        // Solo se abre una carpeta en el Explorador; nunca se ejecuta un archivo descargado.
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe", $"\"{folder}\"") { UseShellExecute = false });
    }

    private void AddLink()
    {
        using var form = new AddLinkForm(_controller);
        form.ShowDialog(this);
    }

    private void RemoveSelectedLink()
    {
        var view = SelectedView();
        if (view is not { IsUserLink: true })
        {
            return;
        }

        var answer = MessageBox.Show(this, $"¿Eliminar el link \"{view.Item.Name}\"? Lo que ya se descargó queda en la carpeta.", "Aifos", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (answer == DialogResult.Yes)
        {
            _controller.RemoveUserLink(view.Item.Id);
        }
    }
}
