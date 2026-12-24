using Aifos.Core.Download;
using Aifos.Core.Services;
using Aifos.Core.State;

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
    private readonly SyncScheduler _scheduler;
    private readonly AppUpdater _updater;
    private readonly ToolStripMenuItem _applyUpdate;
    private bool _paused;
    private bool _exiting;

    public TrayApplicationContext(AppServices services, bool showWindow)
    {
        _services = services;
        Theme.Current = services.Controller.Settings.Theme;
        _mainForm = new MainForm(services.Controller);

        _pauseResume = new ToolStripMenuItem("Pausar todo", null, (_, _) => TogglePauseAll()) { Tag = TrayMenu.PauseGlyph };
        _updater = new AppUpdater(services.Log);
        _applyUpdate = new ToolStripMenuItem("Reiniciar para actualizar Aifos", null, async (_, _) => await ApplyAppUpdateAsync()) { Visible = false, Tag = TrayMenu.UpdateGlyph };
        var menu = new ContextMenuStrip();
        menu.Items.AddRange(TrayMenu.Header());
        menu.Items.Add(new ToolStripMenuItem("Abrir", null, (_, _) => ShowMainWindow()) { Tag = TrayMenu.OpenGlyph, Font = Theme.IsPink ? Theme.BodyStrong : null });
        menu.Items.Add(new ToolStripMenuItem("Buscar actualizaciones", null, async (_, _) => await _mainForm.CheckForUpdatesAsync()) { Tag = TrayMenu.CheckGlyph });
        menu.Items.Add(_pauseResume);
        menu.Items.Add(_applyUpdate);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem("Salir", null, async (_, _) => await ExitAsync()) { Tag = TrayMenu.ExitGlyph });
        ThemeApplier.Apply(menu);

        _tray = new NotifyIcon
        {
            Icon = AppIcon.GetSmall(),
            Text = "Aifos",
            ContextMenuStrip = menu,
            Visible = true,
        };
        _tray.DoubleClick += (_, _) => ShowMainWindow();
        services.Controller.ItemCompleted += (_, e) => RunOnUi(() => Notify(e));
        _mainForm.SettingsSaved += (_, _) =>
        {
            ApplyStartWithWindows();
            ThemeApplier.Apply(menu);
        };
        _scheduler = new SyncScheduler(
            async ct =>
            {
                await services.Controller.CheckForUpdatesAsync(ct);
                await CheckAppUpdateAsync(ct);
            },
            () => TimeSpan.FromHours(services.Controller.Settings.CheckIntervalHours),
            TaskDelayer.Instance,
            services.Log);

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

        ApplyStartWithWindows();
        _ = _mainForm.CheckForUpdatesAsync();
        _ = CheckAppUpdateAsync(CancellationToken.None);
        _scheduler.Start();
    }

    public MainForm MainWindow => _mainForm;

    public NotifyIcon Tray => _tray;

    public void ShowMainWindow() => _mainForm.ShowAndActivate();

    /// <summary>Otra instancia pidió mostrarse (llega desde otro hilo).</summary>
    public void RequestShowFromOtherInstance() => RunOnUi(ShowMainWindow);

    private void RunOnUi(Action action)
    {
        if (!_exiting && _mainForm.IsHandleCreated)
        {
            _mainForm.BeginInvoke(action);
        }
    }

    private async Task CheckAppUpdateAsync(CancellationToken cancellationToken)
    {
        if (!await _updater.CheckAndDownloadAsync(cancellationToken))
        {
            return;
        }

        RunOnUi(() =>
        {
            if (_applyUpdate.Visible)
            {
                return;
            }

            _applyUpdate.Visible = true;
            _tray.ShowBalloonTip(5000, "Hay una versión nueva de Aifos", "Se instala la próxima vez que abras Aifos, o ahora desde el menú del ícono.", ToolTipIcon.Info);
        });
    }

    private async Task ApplyAppUpdateAsync()
    {
        if (_exiting)
        {
            return;
        }

        // Primero se frenan las descargas (quedan para retomar) y después se reinicia con la versión nueva.
        _exiting = true;
        _tray.Visible = false;
        _mainForm.Hide();
        await _scheduler.DisposeAsync();
        await _services.DisposeAsync();
        _updater.ApplyAndRestart();
        _tray.Dispose();
        _mainForm.Dispose();
        ExitThread();
    }

    private void Notify(ItemCompletedEventArgs e)
    {
        var (title, icon) = e.Status switch
        {
            ItemStatus.Instalado => ("Descarga terminada", ToolTipIcon.Info),
            ItemStatus.SinEspacio => ("Sin espacio en disco", ToolTipIcon.Warning),
            _ => ("Falló una descarga", ToolTipIcon.Error),
        };
        var text = e.Status == ItemStatus.Instalado ? $"{e.ItemName} está listo." : $"{e.ItemName}: {e.Error}";
        _tray.ShowBalloonTip(5000, title, Truncate(text, 250), icon);
    }

    private static string Truncate(string text, int max) => text.Length <= max ? text : text[..(max - 1)] + "…";

    private void ApplyStartWithWindows()
    {
        try
        {
            StartupRegistration.Apply(_services.Controller.Settings.StartWithWindows);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            _services.Log.LogWarning("No se pudo configurar el inicio con Windows.", ex);
        }
    }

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
        _pauseResume.Tag = _paused ? TrayMenu.ResumeGlyph : TrayMenu.PauseGlyph;
        _pauseResume.Image = Theme.IsPink ? MenuGlyph.Get((string)_pauseResume.Tag) : null;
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
        await _scheduler.DisposeAsync();
        await _services.DisposeAsync();
        _tray.Dispose();
        _mainForm.Dispose();
        ExitThread();
    }
}
