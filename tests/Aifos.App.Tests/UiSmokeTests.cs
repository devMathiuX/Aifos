using Aifos.Core.Logging;
using Aifos.Core.Manifest;
using Aifos.Core.State;
using Aifos.Core.Storage;

namespace Aifos.App.Tests;

/// <summary>
/// Pruebas de humo de la UI: crean las ventanas sin mostrarlas, para detectar errores
/// de armado (columnas, layouts, eventos). Solo corren en Windows (CI windows-latest).
/// </summary>
public sealed class UiSmokeTests : IAsyncDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "aifos-ui-tests", Guid.NewGuid().ToString("N"));
    private readonly AppServices _services;

    public UiSmokeTests()
    {
        var paths = new AppPaths(_root);
        paths.EnsureRootExists();
        File.WriteAllText(paths.ManifestCacheFile, """
            { "schemaVersion": 1, "items": [ { "id": "pack", "name": "Pack", "version": 2, "extract": true, "destFolder": "Pack", "extractedSize": 10,
              "parts": [ { "url": "https://example.com/pack.7z.001", "size": 5, "sha256": "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef" } ] } ] }
            """);
        _services = AppServices.Create(paths, NullAppLog.Instance);
        _services.Controller.SaveSettings(new AppSettings { DownloadFolder = Path.Combine(_root, "Descargas") });
        _services.Controller.Initialize();
    }

    public async ValueTask DisposeAsync()
    {
        await _services.DisposeAsync();
        Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public void MainForm_MuestraLosItemsDelManifestYLosLinks()
    {
        _services.Controller.AddUserLink("https://example.com/a.zip", "Mi link", null, null);
        using var form = new MainForm(_services.Controller);
        _ = form.Handle;

        var grid = Descendants(form).OfType<DataGridView>().Single();
        Assert.Equal(2, grid.Rows.Count);
        Assert.Equal("Pack", grid.Rows[0].Cells[ItemGrid.NameColumn].Value);
        Assert.Equal("No descargado", grid.Rows[0].Cells[ItemGrid.StatusColumn].Value);
        Assert.Equal("— / v2", grid.Rows[0].Cells[ItemGrid.VersionColumn].Value);
        Assert.Equal("Mi link (link propio)", grid.Rows[1].Cells[ItemGrid.NameColumn].Value);
    }

    [Fact]
    public void Formularios_SeCreanSinErrores()
    {
        using var settings = new SettingsForm(_services.Controller.Settings);
        using var addLink = new AddLinkForm(_services.Controller);
        _ = settings.Handle;
        _ = addLink.Handle;

        Assert.Equal("Configuración", settings.Text);
        Assert.Equal("Agregar link", addLink.Text);
    }

    [Fact]
    public void ItemGrid_ActualizacionDisponible()
    {
        using var grid = ItemGrid.Create();
        var row = grid.Rows[grid.Rows.Add()];
        var item = _services.Controller.GetItems()[0];

        ItemGrid.Fill(row, item with { State = item.State with { Status = ItemStatus.Instalado, InstalledVersion = 1 } });

        Assert.Equal("Actualización disponible", row.Cells[ItemGrid.StatusColumn].Value);
        Assert.Equal("v1 / v2", row.Cells[ItemGrid.VersionColumn].Value);
        Assert.Equal("Actualizar", row.Cells[ItemGrid.ActionColumn].FormattedValue);
        Assert.True(Assert.IsType<PillButtonCell>(row.Cells[ItemGrid.ActionColumn]).Primary);
    }

    [Theory]
    [InlineData(ItemStatus.NoDescargado, "Download")]
    [InlineData(ItemStatus.Descargando, "Pause")]
    [InlineData(ItemStatus.Extrayendo, "Pause")]
    [InlineData(ItemStatus.Pausado, "Resume")]
    [InlineData(ItemStatus.Instalado, "OpenFolder")]
    [InlineData(ItemStatus.ActualizacionDisponible, "Update")]
    [InlineData(ItemStatus.Error, "Retry")]
    public void ItemGrid_AccionPrincipalSegunEstado(ItemStatus status, string expected)
    {
        Assert.Equal(expected, ItemGrid.PrimaryAction(status).ToString());
    }

    [Fact]
    public void UiText_ProgresoLegible()
    {
        var text = UiText.Progress(new Aifos.Core.Download.ItemProgress
        {
            ItemId = "pack",
            Status = ItemStatus.Descargando,
            BytesDone = 1024L * 1024 * 1024,
            TotalBytes = 3L * 1024 * 1024 * 1024,
            BytesPerSecond = 10 * 1024 * 1024,
            CurrentPart = 1,
            PartCount = 2,
        });

        Assert.Equal("parte 1/2 · 1 GB de 3 GB · 10 MB/s · faltan 3 min 24 s", text);
    }

    [Fact]
    public void Temas_SeAplicanEnVivoSinErrores()
    {
        using var form = new MainForm(_services.Controller);
        _ = form.Handle;
        try
        {
            Theme.Current = UiTheme.Clasico;
            form.ApplyTheme();
            Assert.Equal("Aifos", form.Text);

            Theme.Current = UiTheme.Rosa;
            form.ApplyTheme();
            Assert.Equal("Aifos ✿", form.Text);
            Assert.Equal(Theme.Window, form.BackColor);
        }
        finally
        {
            Theme.Current = UiTheme.Rosa;
        }
    }

    [Fact]
    public void AppIcon_CargaLaGemaEmbebida()
    {
        Assert.NotSame(SystemIcons.Application, AppIcon.Get());
        Assert.Equal(SystemInformation.SmallIconSize, AppIcon.GetSmall().Size);
    }

    [Fact]
    public void UiText_TemaRosaUsaMensajesTiernos()
    {
        Assert.Equal("¡Listo! ♡", UiText.Status(ItemStatus.Instalado));
        Assert.Equal("Bajando…", UiText.Status(ItemStatus.Descargando));
    }

    [Fact]
    public void ManifestRules_UrlDelManifestPorDefectoEsValida()
    {
        Assert.True(ManifestRules.IsValidHttpsUrl(AppSettings.DefaultManifestUrl));
    }

    internal static IEnumerable<Control> Descendants(Control parent)
    {
        foreach (Control child in parent.Controls)
        {
            yield return child;
            foreach (var nested in Descendants(child))
            {
                yield return nested;
            }
        }
    }
}
