using System.Text.Json;
using Aifos.Core.Logging;
using Aifos.Core.Storage;

namespace Aifos.Core.State;

/// <summary>Lee y guarda <see cref="AppSettings"/> en settings.json.</summary>
public sealed class SettingsStore
{
    private readonly string _path;
    private readonly IAppLog _log;
    private readonly TimeProvider _time;

    public SettingsStore(AppPaths paths, IAppLog log, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(log);
        ArgumentNullException.ThrowIfNull(time);
        _path = paths.SettingsFile;
        _log = log;
        _time = time;
    }

    /// <summary>
    /// Devuelve la configuración guardada (normalizada). Si no existe, devuelve los valores por defecto.
    /// Si el archivo está corrupto, lo aparta, lo loguea y devuelve los valores por defecto.
    /// </summary>
    public AppSettings Load()
    {
        try
        {
            if (JsonFile.TryRead<AppSettings>(_path, out var settings) && settings is not null)
            {
                return settings.Normalize();
            }
        }
        catch (JsonException ex)
        {
            var moved = JsonFile.QuarantineCorrupt(_path, _time);
            _log.LogError($"settings.json estaba corrupto; se movió a {moved} y se usan los valores por defecto.", ex);
        }

        return new AppSettings();
    }

    public void Save(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        JsonFile.WriteAtomic(_path, settings.Normalize());
    }
}
