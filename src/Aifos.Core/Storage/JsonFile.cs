using System.Text.Json;

namespace Aifos.Core.Storage;

/// <summary>
/// Lectura y escritura de archivos JSON. La escritura es atómica: se escribe a un .tmp
/// y se renombra encima del original, así un corte de luz no deja un archivo a medias.
/// </summary>
public static class JsonFile
{
    /// <summary>
    /// Lee y deserializa un archivo. Devuelve false si no existe.
    /// Lanza <see cref="JsonException"/> si el contenido es inválido.
    /// </summary>
    public static bool TryRead<T>(string path, out T? value)
    {
        value = default;
        if (!File.Exists(path))
        {
            return false;
        }

        using var stream = File.OpenRead(path);
        value = JsonSerializer.Deserialize<T>(stream, AifosJson.Options);
        return true;
    }

    public static void WriteAtomic<T>(string path, T value)
    {
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var tempPath = path + ".tmp";
        using (var stream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            JsonSerializer.Serialize(stream, value, AifosJson.Options);
            stream.Flush(flushToDisk: true);
        }

        File.Move(tempPath, path, overwrite: true);
    }

    /// <summary>
    /// Renombra un archivo corrupto a "nombre.corrupto-AAAAMMDDhhmmss" para no perderlo
    /// y poder empezar de cero. Devuelve la ruta nueva.
    /// </summary>
    public static string QuarantineCorrupt(string path, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        var stamp = timeProvider.GetUtcNow().ToString("yyyyMMddHHmmss", System.Globalization.CultureInfo.InvariantCulture);
        var target = $"{path}.corrupto-{stamp}";
        File.Move(path, target, overwrite: true);
        return target;
    }
}
