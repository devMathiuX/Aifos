using Aifos.Core.Download;
using Aifos.Core.Logging;
using Aifos.Core.Manifest;
using Aifos.Core.State;

namespace Aifos.Core.Services;

/// <summary>
/// Punto único que usa la UI: combina manifest, links propios, estados y cola.
/// Todos los eventos pueden llegar desde hilos del pool: la UI tiene que pasarlos a su hilo.
/// </summary>
public sealed class AifosController : IAsyncDisposable
{
    private readonly SettingsStore _settingsStore;
    private readonly ItemStateStore _states;
    private readonly UserLinksStore _links;
    private readonly IManifestService _manifestService;
    private readonly DownloadQueue _queue;
    private readonly IAppLog _log;
    private readonly SemaphoreSlim _checkLock = new(1, 1);
    private volatile ManifestDocument? _manifest;
    private volatile AppSettings _settings;

    public AifosController(SettingsStore settingsStore, ItemStateStore states, UserLinksStore links, IManifestService manifestService, Func<Func<AppSettings>, DownloadQueue> queueFactory, IAppLog log)
    {
        ArgumentNullException.ThrowIfNull(settingsStore);
        ArgumentNullException.ThrowIfNull(states);
        ArgumentNullException.ThrowIfNull(links);
        ArgumentNullException.ThrowIfNull(manifestService);
        ArgumentNullException.ThrowIfNull(queueFactory);
        ArgumentNullException.ThrowIfNull(log);
        _settingsStore = settingsStore;
        _states = states;
        _links = links;
        _manifestService = manifestService;
        _log = log;
        _settings = settingsStore.Load();
        _queue = queueFactory(() => _settings);
        _queue.StateChanged += (_, state) => StateChanged?.Invoke(this, state);
        _queue.ProgressChanged += (_, progress) => ProgressChanged?.Invoke(this, progress);
        _queue.ItemFinished += OnItemFinished;
    }

    /// <summary>Cambió la lista de ítems (manifest nuevo, link agregado o borrado).</summary>
    public event EventHandler? ItemsChanged;

    public event EventHandler<ItemState>? StateChanged;

    public event EventHandler<ItemProgress>? ProgressChanged;

    /// <summary>Un ítem terminó: para notificar al usuario.</summary>
    public event EventHandler<ItemCompletedEventArgs>? ItemCompleted;

    public AppSettings Settings => _settings;

    public DownloadQueue Queue => _queue;

    /// <summary>Último error al buscar el manifest (null si el último chequeo salió bien).</summary>
    public string? LastManifestError { get; private set; }

    /// <summary>Carga el manifest en caché y retoma lo que quedó en curso. Llamar una vez al arrancar.</summary>
    public void Initialize()
    {
        _manifest = _manifestService.LoadCached();
        var restored = _queue.RestorePending(Find);
        _log.LogInfo($"Aifos iniciado. Ítems del manifest en caché: {_manifest?.Items.Count ?? 0}. Retomados: {restored}.");
    }

    public void SaveSettings(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        _settingsStore.Save(settings);
        _settings = settings.Normalize();
    }

    public IReadOnlyList<ItemView> GetItems()
    {
        var manifestItems = _manifest?.Items ?? [];
        return
        [
            .. manifestItems.Select(i => new ItemView(i, _states.Get(i.Id), IsUserLink: false)),
            .. _links.GetAll().Select(i => new ItemView(i, _states.Get(i.Id), IsUserLink: true)),
        ];
    }

    public ManifestItem? Find(string id) =>
        _manifest?.Items.FirstOrDefault(i => i.Id == id) ?? _links.GetAll().FirstOrDefault(i => i.Id == id);

    public bool DownloadNow(string id) => Find(id) is { } item && _queue.Enqueue(item, priority: true);

    public void Pause(string id) => _queue.Pause(id);

    public void Cancel(string id) => _queue.Cancel(id);

    public void PauseAll() => _queue.PauseAll();

    /// <summary>Vuelve a encolar todos los ítems pausados.</summary>
    public void ResumeAll()
    {
        foreach (var view in GetItems().Where(v => v.State.Status == ItemStatus.Pausado))
        {
            _queue.Enqueue(view.Item, priority: false);
        }
    }

    /// <summary>Prende o apaga "Auto". Si se prende y hay versión nueva, se encola enseguida.</summary>
    public void SetAutoUpdate(string id, bool enabled)
    {
        var state = _states.Update(id, s => s with { AutoUpdate = enabled });
        StateChanged?.Invoke(this, state);
        if (enabled && Find(id) is { } item && UpdatePlanner.ShouldAutoDownload(new ItemView(item, state, false)) && !_queue.IsActive(id))
        {
            _queue.Enqueue(item, priority: false);
        }
    }

    public IReadOnlyList<string> AddUserLink(string url, string name, bool? extract, string? sha256)
    {
        var errors = _links.Add(UserLinkFactory.Create(url, name, extract, sha256));
        if (errors.Count == 0)
        {
            ItemsChanged?.Invoke(this, EventArgs.Empty);
        }

        return errors;
    }

    /// <summary>Borra un link propio (cancela si se estaba bajando). Lo ya descargado queda en disco.</summary>
    public bool RemoveUserLink(string id)
    {
        if (!id.StartsWith(ManifestRules.UserLinkIdPrefix, StringComparison.Ordinal))
        {
            return false;
        }

        _queue.Cancel(id);
        var removed = _links.Remove(id);
        _states.Remove(id);
        if (removed)
        {
            ItemsChanged?.Invoke(this, EventArgs.Empty);
        }

        return removed;
    }

    /// <summary>
    /// Baja el manifest y encola las actualizaciones de los ítems con "Auto".
    /// Si ya hay un chequeo en curso, no arranca otro.
    /// </summary>
    public async Task<ManifestLoadResult?> CheckForUpdatesAsync(CancellationToken cancellationToken)
    {
        if (!await _checkLock.WaitAsync(0, cancellationToken).ConfigureAwait(false))
        {
            return null;
        }

        try
        {
            var result = await _manifestService.RefreshAsync(new Uri(_settings.ManifestUrl), cancellationToken).ConfigureAwait(false);
            if (result.Document is not null)
            {
                _manifest = result.Document;
            }

            LastManifestError = result.Errors.Count > 0 ? string.Join(" ", result.Errors) : null;
            ItemsChanged?.Invoke(this, EventArgs.Empty);
            EnqueueAutoUpdates();
            return result;
        }
        finally
        {
            _checkLock.Release();
        }
    }

    public void EnqueueAutoUpdates()
    {
        foreach (var view in UpdatePlanner.ItemsToAutoDownload(GetItems(), _queue.IsActive))
        {
            _queue.Enqueue(view.Item, priority: false);
        }
    }

    /// <summary>Frena la cola dejando los estados como están, para retomar al reabrir la app.</summary>
    public async ValueTask DisposeAsync()
    {
        await _queue.DisposeAsync().ConfigureAwait(false);
        _checkLock.Dispose();
    }

    private void OnItemFinished(object? sender, ItemState state)
    {
        var name = Find(state.Id)?.Name ?? state.Id;
        ItemCompleted?.Invoke(this, new ItemCompletedEventArgs(state.Id, name, state.Status, state.LastError));
    }
}
