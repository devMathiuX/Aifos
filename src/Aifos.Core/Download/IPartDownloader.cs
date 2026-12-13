using Aifos.Core.Manifest;

namespace Aifos.Core.Download;

public interface IPartDownloader
{
    /// <summary>
    /// Baja una parte a <paramref name="finalPath"/> (pasando por "finalPath.part").
    /// Lanza OperationCanceledException si se cancela; el .part queda para retomar.
    /// </summary>
    Task<PartDownloadResult> DownloadAsync(ManifestPart part, string finalPath, IProgress<DownloadProgress>? progress, CancellationToken cancellationToken);
}
