using Aifos.Core.Download;
using Aifos.Core.Manifest;
using Aifos.Core.State;
using Aifos.Core.Tests.Support;

namespace Aifos.Core.Tests.Queue;

public sealed class DownloadQueueTests : IAsyncDisposable
{
    private readonly TempFolder _temp = new();
    private readonly RecordingLog _log = new();
    private readonly FakeItemProcessor _processor = new();
    private readonly ItemStateStore _states;
    private readonly DownloadQueue _queue;
    private AppSettings _settings = new() { Concurrency = 1 };

    public DownloadQueueTests()
    {
        _states = new ItemStateStore(_temp.Paths, _log, TimeProvider.System);
        _queue = new DownloadQueue(_processor, _states, () => _settings, _log);
    }

    public async ValueTask DisposeAsync()
    {
        await _queue.DisposeAsync();
        _temp.Dispose();
    }

    [Fact]
    public async Task Enqueue_MismoItemDosVeces_NoLoDuplica()
    {
        Assert.True(_queue.Enqueue(Item("a"), priority: false));
        Assert.False(_queue.Enqueue(Item("a"), priority: false));
        await WaitStatus("a", ItemStatus.Descargando);
        Assert.False(_queue.Enqueue(Item("a"), priority: true));

        Assert.Single(_queue.ActiveIds);
    }

    [Fact]
    public async Task Concurrencia1_ElSegundoEsperaEnCola()
    {
        _queue.Enqueue(Item("a"), false);
        _queue.Enqueue(Item("b"), false);
        await WaitStatus("a", ItemStatus.Descargando);

        Assert.Equal(ItemStatus.EnCola, _states.Get("b").Status);

        _processor.Complete("a", new ItemOutcome(ItemStatus.Instalado));
        await WaitStatus("b", ItemStatus.Descargando);
    }

    [Fact]
    public async Task Concurrencia2_CorrenLosDos()
    {
        _settings = _settings with { Concurrency = 2 };

        _queue.Enqueue(Item("a"), false);
        _queue.Enqueue(Item("b"), false);

        await WaitStatus("a", ItemStatus.Descargando);
        await WaitStatus("b", ItemStatus.Descargando);
    }

    [Fact]
    public async Task DescargarAhora_SeAdelantaALaCola()
    {
        _queue.Enqueue(Item("a"), false);
        await WaitStatus("a", ItemStatus.Descargando);
        _queue.Enqueue(Item("auto"), false);
        _queue.Enqueue(Item("ahora"), true);

        _processor.Complete("a", new ItemOutcome(ItemStatus.Instalado));
        await WaitStatus("ahora", ItemStatus.Descargando);

        Assert.Equal(ItemStatus.EnCola, _states.Get("auto").Status);
        Assert.Equal(["a", "ahora"], _processor.Started.ToArray());
    }

    [Fact]
    public async Task Terminado_QuedaInstaladoConLaVersion()
    {
        _queue.Enqueue(Item("a", version: 7), false);
        await WaitStatus("a", ItemStatus.Descargando);

        _processor.Complete("a", new ItemOutcome(ItemStatus.Instalado));
        await WaitStatus("a", ItemStatus.Instalado);

        var state = _states.Get("a");
        Assert.Equal(7, state.InstalledVersion);
        Assert.Null(state.TargetVersion);
        Assert.Empty(_queue.ActiveIds);
    }

    [Fact]
    public async Task Error_GuardaElMensaje()
    {
        _queue.Enqueue(Item("a"), false);
        await WaitStatus("a", ItemStatus.Descargando);

        _processor.Complete("a", new ItemOutcome(ItemStatus.Error, "se rompió"));
        await WaitStatus("a", ItemStatus.Error);

        Assert.Equal("se rompió", _states.Get("a").LastError);
    }

    [Fact]
    public async Task Pausar_EnCurso_QuedaPausadoSinBorrarParciales()
    {
        _queue.Enqueue(Item("a"), false);
        await WaitStatus("a", ItemStatus.Descargando);

        _queue.Pause("a");

        await WaitStatus("a", ItemStatus.Pausado);
        Assert.Empty(_processor.PartialDeleted);
    }

    [Fact]
    public async Task Cancelar_EnCurso_BorraParcialesYVuelveANoDescargado()
    {
        _queue.Enqueue(Item("a"), false);
        await WaitStatus("a", ItemStatus.Descargando);

        _queue.Cancel("a");

        await WaitStatus("a", ItemStatus.NoDescargado);
        Assert.Equal(["a"], _processor.PartialDeleted.ToArray());
    }

    [Fact]
    public async Task Cancelar_UnaActualizacion_VuelveAInstalado()
    {
        _states.Update("a", s => s with { Status = ItemStatus.Instalado, InstalledVersion = 1 });
        _queue.Enqueue(Item("a", version: 2), false);
        await WaitStatus("a", ItemStatus.Descargando);

        _queue.Cancel("a");

        await WaitStatus("a", ItemStatus.Instalado);
        Assert.Equal(1, _states.Get("a").InstalledVersion);
    }

    [Fact]
    public async Task Cancelar_EnCola_LoSaca()
    {
        _queue.Enqueue(Item("a"), false);
        _queue.Enqueue(Item("b"), false);
        await WaitStatus("a", ItemStatus.Descargando);

        _queue.Cancel("b");

        Assert.Equal(ItemStatus.NoDescargado, _states.Get("b").Status);
        Assert.Equal(["a"], _queue.ActiveIds);
    }

    [Fact]
    public async Task PausarTodo_PausaEnCursoYEnCola()
    {
        _queue.Enqueue(Item("a"), false);
        _queue.Enqueue(Item("b"), false);
        await WaitStatus("a", ItemStatus.Descargando);

        _queue.PauseAll();

        await WaitStatus("a", ItemStatus.Pausado);
        await WaitStatus("b", ItemStatus.Pausado);
    }

    [Fact]
    public async Task CerrarLaApp_ConservaElEstadoYAlReabrirSeRetoma()
    {
        _queue.Enqueue(Item("a"), false);
        _queue.Enqueue(Item("b"), false);
        _states.Update("c", s => s with { Status = ItemStatus.Pausado });
        await WaitStatus("a", ItemStatus.Descargando);

        await _queue.DisposeAsync();

        var reopenedStates = new ItemStateStore(_temp.Paths, _log, TimeProvider.System);
        Assert.Equal(ItemStatus.Descargando, reopenedStates.Get("a").Status);
        Assert.Equal(ItemStatus.EnCola, reopenedStates.Get("b").Status);

        var processor = new FakeItemProcessor();
        await using var reopened = new DownloadQueue(processor, reopenedStates, () => _settings with { Concurrency = 2 }, _log);
        var restored = reopened.RestorePending(id => Item(id));

        Assert.Equal(2, restored);
        Assert.Equal(ItemStatus.Pausado, reopenedStates.Get("c").Status);
        await Eventually.TrueAsync(() => processor.Started.Count == 2, "se retoman a y b");
    }

    [Fact]
    public void Restore_ItemQueYaNoExiste_QuedaEnError()
    {
        _states.Update("viejo", s => s with { Status = ItemStatus.Descargando });

        _queue.RestorePending(_ => null);

        Assert.Equal(ItemStatus.Error, _states.Get("viejo").Status);
    }

    private Task WaitStatus(string id, ItemStatus status) =>
        Eventually.TrueAsync(() => _states.Get(id).Status == status, $"{id} en {status} (está en {_states.Get(id).Status})");

    private static ManifestItem Item(string id, int version = 1) => new()
    {
        Id = id,
        Name = id,
        Version = version,
        DestFolder = id,
        Parts = [new ManifestPart { Url = $"https://example.com/{id}.bin" }],
    };
}
