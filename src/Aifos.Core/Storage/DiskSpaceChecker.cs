using Aifos.Core.Download;

namespace Aifos.Core.Storage;

/// <summary>Resultado del chequeo de espacio.</summary>
public sealed record DiskSpaceCheck(long RequiredBytes, long AvailableBytes)
{
    public bool HasEnoughSpace => AvailableBytes >= RequiredBytes;
}

/// <summary>
/// Calcula el espacio necesario antes de empezar un ítem:
/// lo que falta bajar de cada parte + extractedSize (si se extrae) + 5 % de margen.
/// Las partes ya terminadas no suman, y de las que están a medias solo suma lo que falta.
/// Las partes sin tamaño conocido (algunos links propios) no se pueden prever y suman 0.
/// </summary>
public sealed class DiskSpaceChecker
{
    public const double SafetyMargin = 0.05;

    private readonly IDiskSpaceProvider _provider;

    public DiskSpaceChecker(IDiskSpaceProvider provider)
    {
        ArgumentNullException.ThrowIfNull(provider);
        _provider = provider;
    }

    public DiskSpaceCheck Check(ItemLayout layout)
    {
        ArgumentNullException.ThrowIfNull(layout);
        var required = RequiredBytes(layout);
        Directory.CreateDirectory(layout.BaseFolder);
        return new DiskSpaceCheck(required, _provider.GetAvailableFreeSpace(layout.BaseFolder));
    }

    public static long RequiredBytes(ItemLayout layout)
    {
        ArgumentNullException.ThrowIfNull(layout);
        long missing = 0;
        var paths = layout.PartPaths;
        for (var i = 0; i < paths.Count; i++)
        {
            var size = layout.Item.Parts[i].Size ?? 0;
            if (File.Exists(paths[i]))
            {
                continue;
            }

            missing += Math.Max(0, size - PartFiles.PartialLength(paths[i]));
        }

        var extracted = layout.Item.Extract ? layout.Item.ExtractedSize ?? 0 : 0;
        return (long)Math.Ceiling((missing + extracted) * (1 + SafetyMargin));
    }
}
