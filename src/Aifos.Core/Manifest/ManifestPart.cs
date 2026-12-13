namespace Aifos.Core.Manifest;

/// <summary>Un volumen (o archivo único) que se descarga por separado.</summary>
public sealed record ManifestPart
{
    public required string Url { get; init; }

    /// <summary>Tamaño en bytes. Obligatorio en el manifest; opcional en links propios.</summary>
    public long? Size { get; init; }

    /// <summary>SHA-256 en hexadecimal (64 caracteres). Obligatorio en el manifest; opcional en links propios.</summary>
    public string? Sha256 { get; init; }
}
