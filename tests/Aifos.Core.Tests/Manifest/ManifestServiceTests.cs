using System.Net;
using Aifos.Core.Manifest;
using Aifos.Core.Tests.Support;

namespace Aifos.Core.Tests.Manifest;

public sealed class ManifestServiceTests : IDisposable
{
    private static readonly Uri Url = new("https://raw.githubusercontent.com/devMathiuX/Aifos/main/manifest.json");

    private readonly TempFolder _temp = new();
    private readonly RecordingLog _log = new();

    public void Dispose() => _temp.Dispose();

    [Fact]
    public async Task Refresh_ManifestValido_LoDevuelveYLoGuardaEnCache()
    {
        var service = CreateService(FakeHttpHandler.Returning(HttpStatusCode.OK, Samples.ValidManifestJson));

        var result = await service.RefreshAsync(Url, CancellationToken.None);

        Assert.True(result.RemoteSucceeded);
        Assert.Equal("pack-mapas", Assert.Single(result.Document!.Items).Id);
        Assert.True(File.Exists(_temp.Paths.ManifestCacheFile));
        Assert.NotNull(service.LoadCached());
    }

    [Fact]
    public async Task Refresh_ManifestInvalido_DevuelveCacheYLogueaError()
    {
        await CreateService(FakeHttpHandler.Returning(HttpStatusCode.OK, Samples.ValidManifestJson))
            .RefreshAsync(Url, CancellationToken.None);
        var broken = Samples.ValidManifestJson.Replace("\"destFolder\": \"Mapas\"", "\"destFolder\": \"..\\\\..\"", StringComparison.Ordinal);

        var result = await CreateService(FakeHttpHandler.Returning(HttpStatusCode.OK, broken))
            .RefreshAsync(Url, CancellationToken.None);

        Assert.True(result.FromCache);
        Assert.NotEmpty(result.Errors);
        Assert.Equal("pack-mapas", Assert.Single(result.Document!.Items).Id);
        Assert.Single(_log.Errors);
        // La caché no se pisa con el manifest roto.
        Assert.Equal(Samples.ValidManifestJson, File.ReadAllText(_temp.Paths.ManifestCacheFile));
    }

    [Fact]
    public async Task Refresh_ErrorDeRed_DevuelveCache()
    {
        await CreateService(FakeHttpHandler.Returning(HttpStatusCode.OK, Samples.ValidManifestJson))
            .RefreshAsync(Url, CancellationToken.None);

        var result = await CreateService(FakeHttpHandler.Throwing(new HttpRequestException("sin internet")))
            .RefreshAsync(Url, CancellationToken.None);

        Assert.True(result.FromCache);
        Assert.NotNull(result.Document);
        Assert.Single(_log.Warnings);
    }

    [Fact]
    public async Task Refresh_Http404SinCache_DocumentoNull()
    {
        var result = await CreateService(FakeHttpHandler.Returning(HttpStatusCode.NotFound))
            .RefreshAsync(Url, CancellationToken.None);

        Assert.True(result.FromCache);
        Assert.Null(result.Document);
        Assert.NotEmpty(result.Errors);
    }

    [Fact]
    public async Task Refresh_UrlHttp_NoHaceLaPeticion()
    {
        var handler = FakeHttpHandler.Returning(HttpStatusCode.OK, Samples.ValidManifestJson);

        var result = await CreateService(handler).RefreshAsync(new Uri("http://example.com/manifest.json"), CancellationToken.None);

        Assert.Empty(handler.Requests);
        Assert.Contains(result.Errors, e => e.Contains("https://", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Refresh_RespuestaDemasiadoGrande_SeRechaza()
    {
        var huge = new string(' ', ManifestService.MaxManifestBytes + 1);

        var result = await CreateService(FakeHttpHandler.Returning(HttpStatusCode.OK, huge))
            .RefreshAsync(Url, CancellationToken.None);

        Assert.True(result.FromCache);
        Assert.Null(result.Document);
    }

    [Fact]
    public async Task Refresh_CanceladoPorElUsuario_PropagaLaCancelacion()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        var handler = new FakeHttpHandler(_ => throw new OperationCanceledException(cts.Token));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => CreateService(handler).RefreshAsync(Url, cts.Token));
    }

    [Fact]
    public void LoadCached_CacheCorrupta_DevuelveNull()
    {
        _temp.Paths.EnsureRootExists();
        File.WriteAllText(_temp.Paths.ManifestCacheFile, "{ roto");

        Assert.Null(CreateService(FakeHttpHandler.Returning(HttpStatusCode.OK)).LoadCached());
        Assert.Single(_log.Warnings);
    }

    private ManifestService CreateService(FakeHttpHandler handler)
    {
        // El HttpClient no se libera a propósito: lo comparte el servicio durante el test.
#pragma warning disable CA2000
        var http = new HttpClient(handler);
#pragma warning restore CA2000
        return new ManifestService(http, new ManifestCache(_temp.Paths, _log), _log);
    }
}
