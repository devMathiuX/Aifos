namespace Aifos.Core.Manifest;

/// <summary>
/// Un ítem descargable. Se usa el mismo modelo para los ítems del manifest remoto
/// y para los links que agrega el usuario.
/// </summary>
public sealed record ManifestItem
{
    /// <summary>Identificador único y estable (minúsculas, números, '-' y '_').</summary>
    public required string Id { get; init; }

    public required string Name { get; init; }

    public string? Description { get; init; }

    /// <summary>Entero que sube con cada cambio del ítem.</summary>
    public required int Version { get; init; }

    public bool Extract { get; init; }

    /// <summary>Carpeta relativa a la carpeta base de descargas.</summary>
    public required string DestFolder { get; init; }

    /// <summary>Bytes que ocupa una vez extraído. Obligatorio si <see cref="Extract"/> es true (salvo links propios).</summary>
    public long? ExtractedSize { get; init; }

    public required IReadOnlyList<ManifestPart> Parts { get; init; }
}
