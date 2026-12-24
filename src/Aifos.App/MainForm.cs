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
    private readonly StatusStrip _statusStrip = new() { SizingGrip = false };
    private readonly RoundedButton _checkButton = new("Buscar actualizaciones");
    private readonly RoundedButton _addLinkButton = new("Agregar link", primary: false);
    private readonly RoundedButton _removeLinkButton = new("Eliminar link", primary: false) { Enabled = false };
    private readonly RoundedButton _settingsButton = new("Configuración", primary: false);
    private readonly FlowLayoutPanel _toolbar = new() { Dock = DockStyle.Top, AutoSize = true, WrapContents = false };
    private readonly Panel _body = new() { Dock = DockStyle.Fill };
    private readonly CardPanel _card = new() { Dock = DockStyle.Fill };

    // Progreso: como máximo un redibujo cada 100 ms por ítem, y solo de su fila.
    // El timer es de un solo disparo: arranca cuando queda algo pendiente y se frena al vaciarse.
    private const int ProgressIntervalMs = 100;
    private readonly Dictionary<string, ItemProgress> _pendingProgress = [];
    private readonly Dictionary<string, long> _lastProgressPaint = [];
    private readonly System.Windows.Forms.Timer _progressTimer = new() { Interval = ProgressIntervalMs };

    public MainForm(AifosController controller)
    {
        _controller = controller;
        Width = 1240;
        Height = 580;
        MinimumSize = new Size(820, 320);
        StartPosition = FormStartPosition.CenterScreen;
        Icon = AppIcon.Get();
        DoubleBuffered = true;

        _checkButton.Click += async (_, _) => await CheckForUpdatesAsync();
        _addLinkButton.Click += (_, _) => AddLink();
        _removeLinkButton.Click += (_, _) => RemoveSelectedLink();
        _settingsButton.Click += (_, _) => OpenSettings();
        foreach (var button in new[] { _checkButton, _addLinkButton, _removeLinkButton, _settingsButton })
        {
            button.Margin = new Padding(4);
            _toolbar.Controls.Add(button);
        }

        _statusStrip.Items.Add(_statusLabel);
        _card.Controls.Add(_grid);
        _body.Controls.Add(_card);

        Controls.Add(_body);
        Controls.Add(_toolbar);
        Controls.Add(_statusStrip);

        _grid.CellContentClick += OnCellContentClick;
        _grid.CellClick += OnCellClick;
        _grid.CellMouseClick += OnCellMouseClick;
        _grid.SelectionChanged += (_, _) => _removeLinkButton.Enabled = SelectedView()?.IsUserLink == true;
        _progressTimer.Tick += (_, _) => FlushProgress();

        _controller.ItemsChanged += (_, _) => OnUi(RebuildRows);
        _controller.StateChanged += (_, state) => OnUi(() => UpdateRow(state.Id));
        _controller.ProgressChanged += (_, progress) => OnUi(() => QueueProgress(progress));
        ApplyTheme();
    }

    /// <summary>Aplica el tema activo (<see cref="Theme.Current"/>) a toda la ventana.</summary>
    public void ApplyTheme()
    {
        var pink = Theme.IsPink;
        SuspendLayout();
        Text = pink ? "Aifos ✿" : "Aifos";
        _checkButton.Text = pink ? "Buscar actualizaciones ✨" : "Buscar actualizaciones";
        _toolbar.Padding = pink ? new Padding(8, 8, 8, 4) : new Padding(2);
        _body.Padding = pink ? new Padding(12, 4, 12, 8) : Padding.Empty;
        ThemeApplier.Apply(this);
        _statusLabel.ForeColor = pink ? Theme.TextSoft : SystemColors.ControlText;
        ResumeLayout();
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
        var pink = Theme.IsPink;
        _statusLabel.Text = pink ? "Buscando novedades… ✨" : "Buscando actualizaciones...";
        var result = await _controller.CheckForUpdatesAsync(CancellationToken.None);
        _statusLabel.Text = result switch
        {
            null => "Ya se está buscando actualizaciones.",
            { RemoteSucceeded: true } => pink ? $"¡Lista al día! ♡ Actualizada a las {DateTime.Now:HH:mm}." : $"Lista actualizada: {DateTime.Now:HH:mm}.",
            _ => $"No se pudo actualizar la lista (se usa la última guardada). {_controller.LastManifestError}",
        };
    }

    public void OpenSettings()
    {
        using var form = new SettingsForm(_controller.Settings);
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            _controller.SaveSettings(form.Result);
            if (Theme.Current != form.Result.Theme)
            {
                Theme.Current = form.Result.Theme;
                ApplyTheme();
            }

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

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _progressTimer.Dispose();
        }

        base.Dispose(disposing);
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

        _pendingProgress.Clear();
        _statusLabel.Text = _grid.Rows.Count == 0
            ? "Sin ítems por ahora."
            : Theme.IsPink ? $"{_grid.Rows.Count} ítems ♡" : $"{_grid.Rows.Count} ítems.";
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

        // Un cambio de estado manda sobre cualquier progreso que haya quedado en espera.
        _pendingProgress.Remove(id);
        ItemGrid.Fill(row, view);
    }

    private void QueueProgress(ItemProgress progress)
    {
        var id = progress.ItemId;
        var now = Environment.TickCount64;
        if (!_pendingProgress.ContainsKey(id)
            && (!_lastProgressPaint.TryGetValue(id, out var last) || now - last >= ProgressIntervalMs))
        {
            _lastProgressPaint[id] = now;
            ApplyProgress(progress);
            return;
        }

        _pendingProgress[id] = progress;
        if (!_progressTimer.Enabled)
        {
            _progressTimer.Start();
        }
    }

    private void FlushProgress()
    {
        _progressTimer.Stop();
        var now = Environment.TickCount64;
        foreach (var progress in _pendingProgress.Values)
        {
            _lastProgressPaint[progress.ItemId] = now;
            ApplyProgress(progress);
        }

        _pendingProgress.Clear();
    }

    /// <summary>Muestra un progreso en su fila (solo se redibujan las celdas de esa fila).</summary>
    internal void ApplyProgress(ItemProgress progress)
    {
        var row = FindRow(progress.ItemId);
        if (row is not null)
        {
            row.Cells[ItemGrid.ProgressColumn].Value = new ProgressValue(progress.Percent, UiText.Progress(progress));
            ItemGrid.SetStatus(row, progress.Status);
            ItemGrid.SetAction(row, ItemGrid.PrimaryAction(progress.Status));
        }
    }

    private DataGridViewRow? FindRow(string id) =>
        _grid.Rows.Cast<DataGridViewRow>().FirstOrDefault(r => (string?)r.Tag == id);

    private ItemView? SelectedView()
    {
        var id = _grid.CurrentRow?.Tag as string;
        return id is null ? null : _controller.GetItems().FirstOrDefault(v => v.Item.Id == id);
    }

    /// <summary>El switch "Auto" responde a un clic en cualquier parte de su celda.</summary>
    private void OnCellClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0 || _grid.Columns[e.ColumnIndex].Name != ItemGrid.AutoColumn || _grid.Rows[e.RowIndex].Tag is not string id)
        {
            return;
        }

        var view = _controller.GetItems().FirstOrDefault(v => v.Item.Id == id);
        if (view is not null)
        {
            _controller.SetAutoUpdate(id, !view.State.AutoUpdate);
        }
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
            case ItemGrid.ActionColumn when _grid.Rows[e.RowIndex].Cells[e.ColumnIndex].Tag is RowAction action:
                Run(view, action);
                break;
            case ItemGrid.MoreColumn:
                var cell = _grid.GetCellDisplayRectangle(e.ColumnIndex, e.RowIndex, cutOverflow: false);
                ShowRowMenu(view, new Point(cell.Left, cell.Bottom - 4));
                break;
        }
    }

    /// <summary>Clic derecho sobre una fila: la selecciona y abre el mismo menú que "⋯".</summary>
    private void OnCellMouseClick(object? sender, DataGridViewCellMouseEventArgs e)
    {
        if (e.Button != MouseButtons.Right || e.RowIndex < 0 || _grid.Rows[e.RowIndex].Tag is not string id)
        {
            return;
        }

        _grid.CurrentCell = _grid.Rows[e.RowIndex].Cells[ItemGrid.NameColumn];
        var view = _controller.GetItems().FirstOrDefault(v => v.Item.Id == id);
        if (view is not null)
        {
            ShowRowMenu(view, _grid.PointToClient(Cursor.Position));
        }
    }

    private void Run(ItemView view, RowAction action)
    {
        var status = view.State.Status;
        switch (action)
        {
            case RowAction.Pause when UiText.IsBusy(status):
                _controller.Pause(view.Item.Id);
                break;
            case RowAction.OpenFolder:
                OpenFolder(view);
                break;
            case RowAction.Download or RowAction.Update or RowAction.Retry or RowAction.Resume when !UiText.IsBusy(status):
                DownloadNow(view);
                break;
        }
    }

    /// <summary>Menú de una fila con todas sus acciones (las que no entran en el botón principal).</summary>
    private void ShowRowMenu(ItemView view, Point location)
    {
        var status = view.State.Status;
        var busy = UiText.IsBusy(status);
        var menu = new ContextMenuStrip();
        menu.Items.Add(new ToolStripMenuItem("Descargar ahora", null, (_, _) => DownloadNow(view)) { Enabled = !busy });
        if (status == ItemStatus.Pausado)
        {
            menu.Items.Add("Reanudar", null, (_, _) => DownloadNow(view));
        }
        else
        {
            menu.Items.Add(new ToolStripMenuItem("Pausar", null, (_, _) => _controller.Pause(view.Item.Id)) { Enabled = busy });
        }

        menu.Items.Add(new ToolStripMenuItem("Cancelar", null, (_, _) => _controller.Cancel(view.Item.Id)) { Enabled = busy || status == ItemStatus.Pausado });
        menu.Items.Add("Abrir carpeta", null, (_, _) => OpenFolder(view));
        if (view.IsUserLink)
        {
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Eliminar link", null, (_, _) => RemoveSelectedLink());
        }

        ThemeApplier.Apply(menu);
        menu.Closed += (_, _) => BeginInvoke(menu.Dispose);
        menu.Show(_grid, location);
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
