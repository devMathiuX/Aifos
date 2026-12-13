using Aifos.Core.Manifest;

namespace Aifos.Core.Tests.Support;

/// <summary>Servicio de manifest en memoria.</summary>
public sealed class FakeManifestService : IManifestService
{
    public ManifestDocument? Remote { get; set; }

    public ManifestDocument? Cached { get; set; }

    public int Calls { get; private set; }

    public ManifestDocument? LoadCached() => Cached;

    public Task<ManifestLoadResult> RefreshAsync(Uri manifestUrl, CancellationToken cancellationToken)
    {
        Calls++;
        if (Remote is null)
        {
            return Task.FromResult(new ManifestLoadResult { Document = Cached, FromCache = true, Errors = ["sin red"] });
        }

        Cached = Remote;
        return Task.FromResult(new ManifestLoadResult { Document = Remote });
    }
}
