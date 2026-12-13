namespace Aifos.App;

/// <summary>
/// Vive en la bandeja del sistema. Menú: Abrir, Buscar actualizaciones, Pausar/Reanudar todo, Salir.
/// La ventana principal se crea una vez y se oculta al cerrarla.
/// </summary>
internal sealed class TrayApplicationContext : ApplicationContext
{
    private readonly AppServices _services;
    private readonly MainForm _mainForm;
    private readonly NotifyIcon _tray;
    private readonly ToolStripMenuItem _pauseResume;
    private bool _paused;
    private bool _exiting;

    public TrayApplicationContext(AppServices services, bool showWindow)
    {
        _services = services;
        _mainForm = new MainForm(services.Controller);

        _pauseResume = new ToolStripMenuItem("Pausar todo", null, (_, _) => TogglePauseAll());
        var menu = new ContextMenuStrip();
        menu.Items.Add("Abrir", null, (_, _) => ShowMainWindow());
        menu.Items.Add("Buscar actualizaciones", null, async (_, _) => await _mainForm.CheckForUpdatesAsync());
        menu.Items.Add(_pauseResume);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Salir", null, async (_, _) => await ExitAsync());

        _tray = new NotifyIcon
        {
            Icon = AppIcon.Get(),
            Text = "Aifos",
            ContextMenuStrip = menu,
            Visible = true,
        };
        _tray.DoubleClick += (_, _) => ShowMainWindow();

        // Fuerza la creación del handle para poder recibir eventos aunque la ventana esté oculta.
        _ = _mainForm.Handle;
        services.Controller.Initialize();
        if (showWindow || string.IsNullOrWhiteSpace(services.Controller.Settings.DownloadFolder))
        {
            ShowMainWindow();
        }

        if (string.IsNullOrWhiteSpace(services.Controller.Settings.DownloadFolder))
        {
            _mainForm.OpenSettings();
        }

        _ = _mainForm.CheckForUpdatesAsync();
    }

    public MainForm MainWindow => _mainForm;

    public NotifyIcon Tray => _tray;

    public void ShowMainWindow() => _mainForm.ShowAndActivate();

    private void TogglePauseAll()
    {
        if (_paused)
        {
            _services.Controller.ResumeAll();
        }
        else
        {
            _services.Controller.PauseAll();
        }

        _paused = !_paused;
        _pauseResume.Text = _paused ? "Reanudar todo" : "Pausar todo";
    }

    private async Task ExitAsync()
    {
        if (_exiting)
        {
            return;
        }

        _exiting = true;
        _tray.Visible = false;
        _mainForm.Hide();

        // Frena las descargas sin tocar su estado: al volver a abrir Aifos se retoman.
        await _services.DisposeAsync();
        _tray.Dispose();
        _mainForm.Dispose();
        ExitThread();
    }
}
