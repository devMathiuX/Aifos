using Aifos.Core.Manifest;

namespace Aifos.Core.Storage;

/// <summary>
/// Dónde va cada archivo de un ítem dentro de la carpeta base de descargas:
/// - Ítems que se extraen: los volúmenes van a "base\.aifos\volumenes\&lt;id&gt;\" y lo extraído a "base\&lt;destFolder&gt;\".
/// - Ítems que no se extraen: el archivo va directo a "base\&lt;destFolder&gt;\&lt;nombre&gt;".
/// </summary>
public sealed class ItemLayout
{
    public const string InternalFolderName = ".aifos";

    public ItemLayout(string downloadFolder, ManifestItem item)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(downloadFolder);
        ArgumentNullException.ThrowIfNull(item);
        BaseFolder = Path.GetFullPath(downloadFolder);
        Item = item;
        DestinationFolder = Path.Combine(BaseFolder, item.DestFolder.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar));
        VolumesFolder = item.Extract
            ? Path.Combine(BaseFolder, InternalFolderName, "volumenes", item.Id)
            : DestinationFolder;
    }

    public string BaseFolder { get; }

    public ManifestItem Item { get; }

    /// <summary>Carpeta final (donde queda lo extraído o el archivo bajado).</summary>
    public string DestinationFolder { get; }

    /// <summary>Carpeta donde se bajan las partes.</summary>
    public string VolumesFolder { get; }

    /// <summary>Ruta final de cada parte, en el orden del manifest.</summary>
    public IReadOnlyList<string> PartPaths =>
        [.. Item.Parts.Select((part, index) => Path.Combine(VolumesFolder, FileNameFor(part.Url, index)))];

    /// <summary>Nombre de archivo a partir del último segmento de la URL, saneado para Windows.</summary>
    public static string FileNameFor(string url, int index)
    {
        var fallback = $"parte-{index + 1:000}.bin";
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            return fallback;
        }

        var name = Uri.UnescapeDataString(uri.Segments[^1]).Trim();
        if (name.Length == 0 || name.EndsWith('/') || !RelativePathRules.IsSafe(name))
        {
            return fallback;
        }

        return name;
    }
}
