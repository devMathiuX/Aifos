using System.Text.Json;
using Aifos.Core.Logging;
using Aifos.Core.Manifest;
using Aifos.Core.Storage;

namespace Aifos.Core.State;

/// <summary>
/// Links que agrega el usuario. Se guardan solo en esta PC (user-links.json).
/// </summary>
public sealed class UserLinksStore
{
    private readonly string _path;
    private readonly IAppLog _log;
    private readonly TimeProvider _time;
    private readonly Lock _lock = new();
    private readonly List<ManifestItem> _links = [];

    public UserLinksStore(AppPaths paths, IAppLog log, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(log);
        ArgumentNullException.ThrowIfNull(time);
        _path = paths.UserLinksFile;
        _log = log;
        _time = time;
        LoadFromDisk();
    }

    public IReadOnlyList<ManifestItem> GetAll()
    {
        lock (_lock)
        {
            return [.. _links];
        }
    }

    /// <summary>
    /// Valida y agrega un link. Devuelve la lista de errores (vacía si se agregó).
    /// </summary>
    public IReadOnlyList<string> Add(ManifestItem link)
    {
        ArgumentNullException.ThrowIfNull(link);
        var errors = ManifestItemValidator.Validate(link, ItemOrigin.UserLink).ToList();

        lock (_lock)
        {
            if (_links.Any(l => l.Id == link.Id))
            {
                errors.Add($"Ya existe un link con id '{link.Id}'.");
            }

            if (errors.Count > 0)
            {
                return errors;
            }

            _links.Add(link);
            SaveToDisk();
        }

        return errors;
    }

    public bool Remove(string id)
    {
        lock (_lock)
        {
            if (_links.RemoveAll(l => l.Id == id) == 0)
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
            if (!JsonFile.TryRead<List<ManifestItem>>(_path, out var list) || list is null)
            {
                return;
            }

            foreach (var link in list)
            {
                var errors = ManifestItemValidator.Validate(link, ItemOrigin.UserLink);
                if (errors.Count == 0)
                {
                    _links.Add(link);
                }
                else
                {
                    _log.LogWarning($"Se ignora un link propio inválido: {string.Join(" | ", errors)}");
                }
            }
        }
        catch (JsonException ex)
        {
            var moved = JsonFile.QuarantineCorrupt(_path, _time);
            _log.LogError($"user-links.json estaba corrupto; se movió a {moved}.", ex);
        }
    }

    private void SaveToDisk() => JsonFile.WriteAtomic(_path, _links);
}
