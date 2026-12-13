using Aifos.Core.Logging;
using Aifos.Core.Manifest;
using Aifos.Core.State;

namespace Aifos.Core.Download;

/// <summary>
/// Cola de descargas con concurrencia configurable (1 o 2).
/// - "Descargar ahora" entra adelante; las actualizaciones automáticas, al final.
/// - Un ítem nunca está dos veces (ni en cola y en curso a la vez).
/// - Cada cambio de estado se guarda en <see cref="ItemStateStore"/>, así que al reabrir la app
///   <see cref="RestorePending"/> retoma lo que estaba en cola o en curso.
/// </summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "Nombre pedido en la especificación.")]
public sealed class DownloadQueue : IAsyncDisposable
{
    private readonly IItemProcessor _processor;
    private readonly ItemStateStore _states;
    private readonly Func<AppSettings> _settings;
    private readonly IAppLog _log;
    private readonly Lock _lock = new();
    private readonly LinkedList<ManifestItem> _pending = new();
    private readonly Dictionary<string, RunningItem> _running = new(StringComparer.Ordinal);
    private bool _disposed;

    public DownloadQueue(IItemProcessor processor, ItemStateStore states, Func<AppSettings> settings, IAppLog log)
    {
        ArgumentNullException.ThrowIfNull(processor);
        ArgumentNullException.ThrowIfNull(states);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(log);
        _processor = processor;
        _states = states;
        _settings = settings;
        _log = log;
    }

    /// <summary>Se dispara (desde un hilo del pool) cada vez que cambia el estado de un ítem.</summary>
    public event EventHandler<ItemState>? StateChanged;

    /// <summary>Se dispara cuando un ítem termina de procesarse (Instalado, Error o SinEspacio); no al pausar ni cancelar.</summary>
    public event EventHandler<ItemState>? ItemFinished;

    /// <summary>Se dispara (desde un hilo del pool) con el progreso de los ítems en curso.</summary>
    public event EventHandler<ItemProgress>? ProgressChanged;

    /// <summary>Ids en cola o en curso.</summary>
    public IReadOnlyCollection<string> ActiveIds
    {
        get
        {
            lock (_lock)
            {
                return [.. _pending.Select(i => i.Id), .. _running.Keys];
            }
        }
    }

    public bool IsActive(string id)
    {
        lock (_lock)
        {
            return _running.ContainsKey(id) || _pending.Any(i => i.Id == id);
        }
    }

    /// <summary>
    /// Encola un ítem. Con <paramref name="priority"/> (botón "Descargar ahora") va primero en la cola.
    /// Devuelve false si ya estaba en cola o en curso (aunque, si tenía prioridad, se adelanta).
    /// </summary>
    public bool Enqueue(ManifestItem item, bool priority)
    {
        ArgumentNullException.ThrowIfNull(item);
        ItemState queued;
        lock (_lock)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_running.ContainsKey(item.Id))
            {
                return false;
            }

            var existing = _pending.FirstOrDefault(i => i.Id == item.Id);
            if (existing is not null)
            {
                if (priority)
                {
                    _pending.Remove(existing);
                    _pending.AddFirst(item);
                }

                return false;
            }

            if (priority)
            {
                _pending.AddFirst(item);
            }
            else
            {
                _pending.AddLast(item);
            }

            // Se guarda dentro del lock para que nunca pise un "Descargando" que llegue justo después.
            queued = _states.Update(item.Id, s => s with { Status = ItemStatus.EnCola, TargetVersion = item.Version, LastError = null });
        }

        StateChanged?.Invoke(this, queued);
        Pump();
        return true;
    }

    /// <summary>Pausa un ítem en cola o en curso; se conservan los .part.</summary>
    public void Pause(string id) => Stop(id, StopReason.Pause);

    /// <summary>Cancela un ítem en cola o en curso y borra lo bajado a medias.</summary>
    public void Cancel(string id) => Stop(id, StopReason.Cancel);

    public void PauseAll()
    {
        foreach (var id in ActiveIds)
        {
            Pause(id);
        }
    }

    /// <summary>
    /// Al arrancar la app: vuelve a encolar lo que estaba en cola o en curso cuando se cerró.
    /// Los ítems pausados quedan pausados. <paramref name="catalog"/> busca un ítem por id.
    /// </summary>
    public int RestorePending(Func<string, ManifestItem?> catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        var restored = 0;
        foreach (var state in _states.GetAll())
        {
            if (state.Status is not (ItemStatus.EnCola or ItemStatus.Descargando or ItemStatus.Verificando or ItemStatus.Extrayendo))
            {
                continue;
            }

            var item = catalog(state.Id);
            if (item is null)
            {
                SetState(state.Id, s => s with { Status = ItemStatus.Error, LastError = "El ítem ya no está en el manifest." });
                continue;
            }

            if (Enqueue(item, priority: false))
            {
                restored++;
            }
        }

        return restored;
    }

    /// <summary>Frena todo sin cambiar los estados guardados (para retomar al reabrir) y espera a que termine.</summary>
    public async ValueTask DisposeAsync()
    {
        Task[] tasks;
        lock (_lock)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _pending.Clear();
            foreach (var running in _running.Values)
            {
                running.Stop(StopReason.Shutdown);
            }

            tasks = [.. _running.Values.Select(r => r.Task)];
        }

        await Task.WhenAll(tasks).ConfigureAwait(false);
    }

    private void Stop(string id, StopReason reason)
    {
        ManifestItem? removedFromQueue = null;
        lock (_lock)
        {
            if (_running.TryGetValue(id, out var running))
            {
                running.Stop(reason);
                return;
            }

            removedFromQueue = _pending.FirstOrDefault(i => i.Id == id);
            if (removedFromQueue is null)
            {
                return;
            }

            _pending.Remove(removedFromQueue);
        }

        FinishStopped(removedFromQueue, reason);
    }

    private void Pump()
    {
        lock (_lock)
        {
            var limit = Math.Clamp(_settings().Concurrency, AppSettings.MinConcurrency, AppSettings.MaxConcurrency);
            while (!_disposed && _running.Count < limit && _pending.First is { } node)
            {
                _pending.RemoveFirst();
                var running = new RunningItem(node.Value);
                _running[node.Value.Id] = running;
                running.Task = Task.Run(() => RunAsync(running));
            }
        }
    }

    private async Task RunAsync(RunningItem running)
    {
        var item = running.Item;
        try
        {
            var progress = new InlineProgress<ItemProgress>(p => ProgressChanged?.Invoke(this, p));
            var outcome = await _processor
                .ProcessAsync(item, status => SetState(item.Id, s => s with { Status = status }), progress, running.Token)
                .ConfigureAwait(false);
            var final = SetState(item.Id, s => outcome.Status == ItemStatus.Instalado
                ? s with { Status = ItemStatus.Instalado, InstalledVersion = item.Version, TargetVersion = null, LastError = null }
                : s with { Status = outcome.Status, LastError = outcome.Error });
            ItemFinished?.Invoke(this, final);
        }
        catch (OperationCanceledException) when (running.Reason != StopReason.None)
        {
            FinishStopped(item, running.Reason);
        }
#pragma warning disable CA1031 // Un error inesperado de un ítem no puede tirar abajo la cola.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            _log.LogError($"{item.Id}: error inesperado.", ex);
            var final = SetState(item.Id, s => s with { Status = ItemStatus.Error, LastError = ex.Message });
            ItemFinished?.Invoke(this, final);
        }
        finally
        {
            lock (_lock)
            {
                _running.Remove(item.Id);
            }

            running.Dispose();
            Pump();
        }
    }

    private void FinishStopped(ManifestItem item, StopReason reason)
    {
        switch (reason)
        {
            case StopReason.Pause:
                SetState(item.Id, s => s with { Status = ItemStatus.Pausado });
                break;
            case StopReason.Cancel:
                TryDeletePartial(item);
                SetState(item.Id, s => s with
                {
                    Status = s.InstalledVersion is null ? ItemStatus.NoDescargado : ItemStatus.Instalado,
                    TargetVersion = null,
                    LastError = null,
                });
                break;
            default:
                // Shutdown: el estado guardado queda como estaba para retomar al abrir.
                break;
        }
    }

    private void TryDeletePartial(ManifestItem item)
    {
        try
        {
            _processor.DeletePartialFiles(item);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log.LogWarning($"{item.Id}: no se pudieron borrar los archivos parciales.", ex);
        }
    }

    private ItemState SetState(string id, Func<ItemState, ItemState> change)
    {
        var state = _states.Update(id, change);
        StateChanged?.Invoke(this, state);
        return state;
    }
}
