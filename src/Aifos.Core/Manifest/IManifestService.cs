namespace Aifos.Core.Manifest;

public interface IManifestService
{
    /// <summary>Baja el manifest; si falla o es inválido, devuelve el último válido de la caché.</summary>
    Task<ManifestLoadResult> RefreshAsync(Uri manifestUrl, CancellationToken cancellationToken);

    /// <summary>Devuelve el último manifest válido guardado, sin tocar la red.</summary>
    ManifestDocument? LoadCached();
}
