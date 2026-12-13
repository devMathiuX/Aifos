using System.Text.Json;
using Aifos.Core.Logging;
using Aifos.Core.Storage;

namespace Aifos.Core.State;

/// <summary>
/// Guarda el estado de todos los ítems en un solo JSON. Es seguro usarlo desde varios hilos.
/// Cada cambio se escribe a disco enseguida (escritura atómica), así sobrevive a un cierre inesperado.
/// </summary>
public sealed class ItemStateStore
{
    private readonly string _path;
    private readonly IAppLog _log;
    private readonly TimeProvider _time;
    private readonly Lock _lock = new();
    private readonly Dictionary<string, ItemState> _states = new(StringComparer.Ordinal);

    public ItemStateStore(AppPaths paths, IAppLog log, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(log);
        ArgumentNullException.ThrowIfNull(time);
        _path = paths.ItemStatesFile;
        _log = log;
        _time = time;
        LoadFromDisk();
    }

    public IReadOnlyList<ItemState> GetAll()
    {
        lock (_lock)
        {
            return [.. _states.Values.OrderBy(s => s.Id, StringComparer.Ordinal)];
        }
    }

    /// <summary>Devuelve el estado guardado, o uno nuevo en NoDescargado si el ítem nunca se tocó.</summary>
    public ItemState Get(string id)
    {
        ArgumentException.ThrowIfNullOrEmpty(id);
        lock (_lock)
        {
            return _states.TryGetValue(id, out var state) ? state : new ItemState { Id = id };
        }
    }

    /// <summary>Aplica un cambio al estado actual del ítem y lo persiste. Devuelve el estado nuevo.</summary>
    public ItemState Update(string id, Func<ItemState, ItemState> change)
    {
        ArgumentException.ThrowIfNullOrEmpty(id);
        ArgumentNullException.ThrowIfNull(change);
        lock (_lock)
        {
            var current = _states.TryGetValue(id, out var existing) ? existing : new ItemState { Id = id };
            var updated = change(current) with { Id = id, UpdatedAt = _time.GetUtcNow() };
            _states[id] = updated;
            SaveToDisk();
            return updated;
        }
    }

    public bool Remove(string id)
    {
        lock (_lock)
        {
            if (!_states.Remove(id))
            {
                return false;
            }

            SaveToDisk();
            return true;
        }
    }

    private void LoadFromDisk()
    {
        try
        {
            if (JsonFile.TryRead<List<ItemState>>(_path, out var list) && list is not null)
            {
                foreach (var state in list)
                {
                    _states[state.Id] = state;
                }
            }
        }
        catch (JsonException ex)
        {
            var moved = JsonFile.QuarantineCorrupt(_path, _time);
            _log.LogError($"El archivo de estado estaba corrupto; se movió a {moved} y se empieza de cero.", ex);
        }
    }

    private void SaveToDisk()
    {
        JsonFile.WriteAtomic(_path, _states.Values.OrderBy(s => s.Id, StringComparer.Ordinal).ToList());
    }
}
