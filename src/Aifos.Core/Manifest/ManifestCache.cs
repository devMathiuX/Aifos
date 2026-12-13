using Aifos.Core.Logging;
using Aifos.Core.Storage;

namespace Aifos.Core.Manifest;

/// <summary>
/// Guarda en disco el texto del último manifest válido, tal como llegó del servidor.
/// </summary>
public sealed class ManifestCache
{
    private readonly string _path;
    private readonly IAppLog _log;

    public ManifestCache(AppPaths paths, IAppLog log)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(log);
        _path = paths.ManifestCacheFile;
        _log = log;
    }

    /// <summary>Devuelve el manifest en caché, o null si no hay o si el archivo ya no es válido.</summary>
    public ManifestDocument? Load()
    {
        if (!File.Exists(_path))
        {
            return null;
        }

        try
        {
            var result = ManifestParser.Parse(File.ReadAllText(_path));
            if (result.IsValid)
            {
                return result.Document;
            }

            _log.LogWarning($"El manifest en caché es inválido y se ignora: {string.Join(" | ", result.Errors)}");
        }
        catch (IOException ex)
        {
            _log.LogWarning("No se pudo leer el manifest en caché.", ex);
        }

        return null;
    }

    /// <summary>Guarda el JSON (que ya se validó) de forma atómica.</summary>
    public void Save(string validJson)
    {
        ArgumentNullException.ThrowIfNull(validJson);
        var directory = Path.GetDirectoryName(_path)!;
        Directory.CreateDirectory(directory);
        var tempPath = _path + ".tmp";
        File.WriteAllText(tempPath, validJson);
        File.Move(tempPath, _path, overwrite: true);
    }
}
