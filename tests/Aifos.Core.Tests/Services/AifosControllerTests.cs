using Aifos.Core.Download;
using Aifos.Core.Manifest;
using Aifos.Core.Services;
using Aifos.Core.State;
using Aifos.Core.Tests.Support;

namespace Aifos.Core.Tests.Services;

public sealed class AifosControllerTests : IAsyncDisposable
{
    private readonly TempFolder _temp = new();
    private readonly RecordingLog _log = new();
    private readonly FakeItemProcessor _processor = new();
    private readonly FakeManifestService _manifest = new();
    private readonly ItemStateStore _states;
    private readonly UserLinksStore _links;
    private readonly AifosController _controller;

    public AifosControllerTests()
    {
        var settings = new SettingsStore(_temp.Paths, _log, TimeProvider.System);
        settings.Save(new AppSettings { DownloadFolder = Path.Combine(_temp.Path, "Descargas") });
        _states = new ItemStateStore(_temp.Paths, _log, TimeProvider.System);
        _links = new UserLinksStore(_temp.Paths, _log, TimeProvider.System);
        _controller = new AifosController(settings, _states, _links, _manifest, s => new DownloadQueue(_processor, _states, s, _log), _log);
    }

    public async ValueTask DisposeAsync()
    {
        await _controller.DisposeAsync();
        _temp.Dispose();
    }

    [Fact]
    public async Task SubirLaVersionConAuto_SeEncolaEnElSiguienteChequeo()
    {
        _states.Update("pack-mapas", s => s with { Status = ItemStatus.Instalado, InstalledVersion = 2, AutoUpdate = true });
        _manifest.Remote = Samples.Document(Samples.Item());

        await _controller.CheckForUpdatesAsync(CancellationToken.None);

        await Eventually.TrueAsync(() => _processor.Started.Contains("pack-mapas"), "se baja la v3 sola");
    }

    [Fact]
    public async Task SubirLaVersionSinAuto_SoloMuestraActualizacionDisponible()
    {
        _states.Update("pack-mapas", s => s with { Status = ItemStatus.Instalado, InstalledVersion = 2 });
        _manifest.Remote = Samples.Document(Samples.Item());

        await _controller.CheckForUpdatesAsync(CancellationToken.None);

        var view = Assert.Single(_controller.GetItems());
        Assert.Equal(ItemStatus.ActualizacionDisponible, view.DisplayStatus);
        Assert.Empty(_processor.Started);
    }

    [Fact]
    public async Task ManifestCaido_UsaElDeCacheYGuardaElError()
    {
        _manifest.Cached = Samples.Document(Samples.Item());
        _controller.Initialize();

        var result = await _controller.CheckForUpdatesAsync(CancellationToken.None);

        Assert.True(result!.FromCache);
        Assert.Single(_controller.GetItems());
        Assert.NotNull(_controller.LastManifestError);
    }

    [Fact]
    public async Task ActivarAuto_ConVersionNueva_EncolaEnseguida()
    {
        _manifest.Cached = Samples.Document(Samples.Item());
        _controller.Initialize();

        _controller.SetAutoUpdate("pack-mapas", true);

        await Eventually.TrueAsync(() => _processor.Started.Contains("pack-mapas"), "se encola al activar Auto");
        Assert.True(_states.Get("pack-mapas").AutoUpdate);
    }

    [Fact]
    public async Task LinkPropio_SeAgregaSeDescargaYSeBorra()
    {
        var changes = 0;
        _controller.ItemsChanged += (_, _) => changes++;

        Assert.Empty(_controller.AddUserLink("https://example.com/a.zip", "Mi zip", null, null));
        var link = Assert.Single(_controller.GetItems());
        Assert.True(link.IsUserLink);
        Assert.True(link.Item.Extract);

        Assert.True(_controller.DownloadNow(link.Item.Id));
        await Eventually.TrueAsync(() => _processor.Started.Contains(link.Item.Id), "empieza la descarga");

        Assert.True(_controller.RemoveUserLink(link.Item.Id));
        Assert.Empty(_controller.GetItems());
        Assert.Equal(2, changes);
    }

    [Fact]
    public void RemoveUserLink_ItemDelManifest_NoSeBorra()
    {
        _manifest.Cached = Samples.Document(Samples.Item());
        _controller.Initialize();

        Assert.False(_controller.RemoveUserLink("pack-mapas"));
    }

    [Fact]
    public async Task ItemTerminado_DisparaItemCompleted()
    {
        _manifest.Cached = Samples.Document(Samples.Item());
        _controller.Initialize();
        ItemCompletedEventArgs? completed = null;
        _controller.ItemCompleted += (_, e) => completed = e;

        _controller.DownloadNow("pack-mapas");
        await Eventually.TrueAsync(() => _processor.Started.Contains("pack-mapas"), "empieza");
        _processor.Complete("pack-mapas", new ItemOutcome(ItemStatus.SinEspacio, "falta lugar"));

        await Eventually.TrueAsync(() => completed is not null, "avisa que terminó");
        Assert.Equal("Pack de mapas", completed!.ItemName);
        Assert.Equal(ItemStatus.SinEspacio, completed.Status);
    }

    [Fact]
    public async Task PausarTodoYReanudarTodo()
    {
        _manifest.Cached = Samples.Document(Samples.Item());
        _controller.Initialize();
        _controller.DownloadNow("pack-mapas");
        await Eventually.TrueAsync(() => _processor.Started.Count == 1, "empieza");

        _controller.PauseAll();
        await Eventually.TrueAsync(() => _states.Get("pack-mapas").Status == ItemStatus.Pausado, "se pausa");
        _controller.ResumeAll();

        await Eventually.TrueAsync(() => _processor.Started.Count == 2, "se retoma");
    }

    [Fact]
    public void SaveSettings_SeAplicaEnseguida()
    {
        _controller.SaveSettings(_controller.Settings with { Concurrency = 2, CheckIntervalHours = 12 });

        Assert.Equal(2, _controller.Settings.Concurrency);
        Assert.Equal(12, new SettingsStore(_temp.Paths, _log, TimeProvider.System).Load().CheckIntervalHours);
    }
}
