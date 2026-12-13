using Aifos.Core.Download;
using Aifos.Core.Manifest;
using Aifos.Core.Tests.Support;

namespace Aifos.Core.Tests.Download;

/// <summary>
/// Prueba con un servidor HTTP real en localhost y el HttpClient real de la app:
/// GitHub redirige las descargas a otro host, y el header Range tiene que llegar al destino final.
/// </summary>
public sealed class RedirectRangeTests : IDisposable
{
    private readonly TempFolder _temp = new();

    public void Dispose() => _temp.Dispose();

    [Fact]
    public async Task HttpClientReal_SigueElRedirectYConservaElRange()
    {
        var data = TestData.RandomBytes(200_000);
        await using var server = new LocalHttpServer(data);
        var finalPath = Path.Combine(_temp.Path, "pack.bin");
        File.WriteAllBytes(PartFiles.PartPathFor(finalPath), data[..75_000]);
        using var http = DownloadHttpClient.Create();
        var downloader = new PartDownloader(http, new PartDownloaderOptions { RequireHttps = false }, new RecordingDelayer(), TimeProvider.System, Aifos.Core.Logging.NullAppLog.Instance);
        var part = new ManifestPart { Url = server.RedirectUrl, Size = data.Length, Sha256 = TestData.Sha256Hex(data) };

        var result = await downloader.DownloadAsync(part, finalPath, null, CancellationToken.None);

        Assert.Equal(PartDownloadOutcome.Completada, result.Outcome);
        Assert.Equal(data, File.ReadAllBytes(finalPath));
        Assert.Equal(["/redirect|bytes=75000-", "/files/pack.bin|bytes=75000-"], server.Log.ToArray());
    }
}
