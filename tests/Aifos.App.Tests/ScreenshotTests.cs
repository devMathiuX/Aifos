using Aifos.Core.Download;
using Aifos.Core.Logging;
using Aifos.Core.State;
using Aifos.Core.Storage;

namespace Aifos.App.Tests;

/// <summary>
/// Saca capturas de las ventanas (sin mostrarlas en pantalla) para revisar el diseño.
/// Solo genera archivos si existe la variable de entorno AIFOS_SCREENSHOTS con la carpeta destino;
/// el CI la define y sube las capturas como artefacto.
/// </summary>
public sealed class ScreenshotTests : IAsyncDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "aifos-shots", Guid.NewGuid().ToString("N"));
    private readonly string? _output = Environment.GetEnvironmentVariable("AIFOS_SCREENSHOTS");
    private readonly AppServices _services;

    public ScreenshotTests()
    {
        var paths = new AppPaths(_root);
        paths.EnsureRootExists();
        File.WriteAllText(paths.ManifestCacheFile, """
            { "schemaVersion": 1, "items": [
              { "id": "core", "name": "Aifos Core", "version": 4, "extract": false, "destFolder": "Core",
                "parts": [ { "url": "https://example.com/core.bin", "size": 5, "sha256": "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef" } ] },
              { "id": "plugins", "name": "Plugin Pack", "version": 2, "extract": true, "destFolder": "Plugins", "extractedSize": 10,
                "parts": [ { "url": "https://example.com/p.7z.001", "size": 5, "sha256": "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef" },
                           { "url": "https://example.com/p.7z.002", "size": 5, "sha256": "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef" } ] },
              { "id": "mapas", "name": "Pack de mapas", "version": 3, "extract": true, "destFolder": "Mapas", "extractedSize": 10,
                "parts": [ { "url": "https://example.com/m.zip", "size": 5, "sha256": "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef" } ] }
            ] }
            """);
        _services = AppServices.Create(paths, NullAppLog.Instance);
        _services.Controller.SaveSettings(new AppSettings { DownloadFolder = Path.Combine(_root, "Descargas") });
        _services.Controller.Initialize();
        _services.Controller.AddUserLink("https://example.com/fotos.zip", "Mis fotos", null, null);
        _services.Controller.SetAutoUpdate("core", true);
        _services.Controller.SetAutoUpdate("plugins", true);
    }

    private readonly List<AppServices> _extra = [];

    /// <summary>Controlador sin ítems, para la captura de la lista vacía.</summary>
    private Aifos.Core.Services.AifosController EmptyController()
    {
        var paths = new AppPaths(Path.Combine(_root, "vacio-" + _extra.Count));
        paths.EnsureRootExists();
        var services = AppServices.Create(paths, NullAppLog.Instance);
        services.Controller.Initialize();
        _extra.Add(services);
        return services.Controller;
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var extra in _extra)
        {
            await extra.DisposeAsync();
        }

        Theme.Current = UiTheme.Rosa;
        await _services.DisposeAsync();
        Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public void Capturas()
    {
        if (string.IsNullOrWhiteSpace(_output))
        {
            return;
        }

        Directory.CreateDirectory(_output);
        foreach (var theme in new[] { UiTheme.Rosa, UiTheme.Clasico })
        {
            Theme.Current = theme;
            var suffix = theme == UiTheme.Rosa ? "rosa" : "clasico";
            using (var main = new MainForm(_services.Controller))
            {
                // La pantalla del CI es de 1024 px: se achica la ventana para que entre entera.
                main.Width = 1000;
                _ = main.Handle;
                FakeProgress(main);
                Save(main, $"ventana-principal-{suffix}.png");
            }

            using (var empty = new MainForm(EmptyController()))
            {
                empty.Width = 1000;
                Save(empty, $"lista-vacia-{suffix}.png");
            }

            using (var settings = new SettingsForm(_services.Controller.Settings))
            {
                Save(settings, $"configuracion-{suffix}.png");
            }

            using (var addLink = new AddLinkForm(_services.Controller))
            {
                Save(addLink, $"agregar-link-{suffix}.png");
            }

            SaveMenu($"menu-bandeja-{suffix}.png");
        }

        Assert.NotEmpty(Directory.GetFiles(_output, "*.png"));
    }

    private void FakeProgress(MainForm main)
    {
        var grid = UiSmokeTests.Descendants(main).OfType<DataGridView>().Single();
        var core = _services.Controller.GetItems().Single(v => v.Item.Id == "core");
        var row = grid.Rows.Cast<DataGridViewRow>().Single(r => (string?)r.Tag == "core");
        ItemGrid.Fill(row, core with { State = core.State with { Status = ItemStatus.Instalado, InstalledVersion = 4 } });

        main.ApplyProgress(new ItemProgress
        {
            ItemId = "plugins",
            Status = ItemStatus.Descargando,
            BytesDone = 3L * 1024 * 1024 * 1024,
            TotalBytes = 4L * 1024 * 1024 * 1024,
            BytesPerSecond = 12 * 1024 * 1024,
            CurrentPart = 2,
            PartCount = 2,
        });
        main.ApplyProgress(new ItemProgress
        {
            ItemId = "mapas",
            Status = ItemStatus.Extrayendo,
            BytesDone = 400L * 1024 * 1024,
            TotalBytes = 1024L * 1024 * 1024,
        });
    }

    private void Save(Form form, string name)
    {
        form.StartPosition = FormStartPosition.Manual;
        form.Location = new Point(40, 40);
        form.ShowInTaskbar = false;
        form.TopMost = true;
        form.Show();
        form.Refresh();
        Application.DoEvents();
        using var bitmap = new Bitmap(form.Width, form.Height);

        // Primero se copia lo que se ve en pantalla (lo más fiel). Si el escritorio no está disponible
        // (sale todo negro), se usa DrawToBitmap.
        using (var g = Graphics.FromImage(bitmap))
        {
            g.CopyFromScreen(form.Location, Point.Empty, form.Size);
        }

        if (IsBlank(bitmap))
        {
            form.DrawToBitmap(bitmap, new Rectangle(Point.Empty, form.Size));
        }

        bitmap.Save(Path.Combine(_output!, name), System.Drawing.Imaging.ImageFormat.Png);
        form.Hide();
    }

    private static bool IsBlank(Bitmap bitmap)
    {
        for (var x = 0; x < bitmap.Width; x += 37)
        {
            for (var y = 0; y < bitmap.Height; y += 23)
            {
                if (bitmap.GetPixel(x, y).ToArgb() != Color.Black.ToArgb())
                {
                    return false;
                }
            }
        }

        return true;
    }

    /// <summary>Menú de la bandeja con los mismos ítems que el real.</summary>
    private void SaveMenu(string name)
    {
        using var menu = new ContextMenuStrip();
        menu.Items.AddRange(TrayMenu.Header());
        menu.Items.Add(new ToolStripMenuItem("Abrir") { Tag = TrayMenu.OpenGlyph, Font = Theme.IsPink ? Theme.BodyStrong : null });
        menu.Items.Add(new ToolStripMenuItem("Buscar actualizaciones") { Tag = TrayMenu.CheckGlyph });
        menu.Items.Add(new ToolStripMenuItem("Pausar todo") { Tag = TrayMenu.PauseGlyph });
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem("Salir") { Tag = TrayMenu.ExitGlyph });
        ThemeApplier.Apply(menu);
        menu.Show(new Point(60, 60));
        if (menu.Items[3] is ToolStripMenuItem hover)
        {
            hover.Select();
        }

        Application.DoEvents();
        using var bitmap = new Bitmap(menu.Width, menu.Height);
        menu.DrawToBitmap(bitmap, new Rectangle(Point.Empty, menu.Size));
        bitmap.Save(Path.Combine(_output!, name), System.Drawing.Imaging.ImageFormat.Png);
        menu.Close();
    }
}
