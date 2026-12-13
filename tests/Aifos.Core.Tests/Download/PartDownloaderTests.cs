using System.Net;
using Aifos.Core.Download;
using Aifos.Core.Manifest;
using Aifos.Core.Tests.Support;

namespace Aifos.Core.Tests.Download;

public sealed class PartDownloaderTests : IDisposable
{
    private const int Size = 300_000;

    private readonly TempFolder _temp = new();
    private readonly RecordingLog _log = new();
    private readonly RecordingDelayer _delayer = new();
    private readonly byte[] _data = TestData.RandomBytes(Size);
    private readonly FakeFileServer _server;
    private readonly HttpClient _http;

    public PartDownloaderTests()
    {
        _server = new FakeFileServer(_data);
        _http = new HttpClient(_server);
    }

    private string FinalPath => Path.Combine(_temp.Path, "destino", "pack.7z.001");

    private string PartPath => FinalPath + ".part";

    public void Dispose()
    {
        _http.Dispose();
        _server.Dispose();
        _temp.Dispose();
    }

    [Fact]
    public async Task Download_Normal_BajaVerificaYRenombra()
    {
        var result = await DownloadAsync();

        Assert.Equal(PartDownloadOutcome.Completada, result.Outcome);
        Assert.Equal(_data, File.ReadAllBytes(FinalPath));
        Assert.False(File.Exists(PartPath));
        Assert.Equal(new long?[] { null }, _server.RequestedRanges);
    }

    [Fact]
    public async Task Download_ConPartExistente_PideRangeYContinua()
    {
        WritePartial(100_000);

        var result = await DownloadAsync();

        Assert.Equal(PartDownloadOutcome.Completada, result.Outcome);
        Assert.Equal(new long?[] { 100_000 }, _server.RequestedRanges);
        Assert.Equal(_data, File.ReadAllBytes(FinalPath));
    }

    [Fact]
    public async Task Download_ServidorIgnoraRange_ReiniciaLaParte()
    {
        WritePartial(100_000, corrupt: true);
        _server.Override = (_, _) => FakeFileServer.Full(_data);

        var result = await DownloadAsync();

        Assert.Equal(PartDownloadOutcome.Completada, result.Outcome);
        Assert.Equal(_data, File.ReadAllBytes(FinalPath));
        Assert.Contains(_log.Warnings, w => w.Contains("ignoró el Range", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Download_ContentRangeIncorrecto_ReiniciaDesdeCero()
    {
        WritePartial(100_000);
        _server.Override = (i, _) => i == 0 ? FakeFileServer.Partial(_data, 50_000) : null;

        var result = await DownloadAsync();

        Assert.Equal(PartDownloadOutcome.Completada, result.Outcome);
        Assert.Equal(new long?[] { 100_000, null }, _server.RequestedRanges);
        Assert.Equal(_data, File.ReadAllBytes(FinalPath));
    }

    [Fact]
    public async Task Download_CorteDeRed_ReanudaDesdeDondeQuedo()
    {
        _server.Override = (i, _) => i == 0 ? FakeFileServer.CutAfter(FakeFileServer.Full(_data), 120_000) : null;

        var result = await DownloadAsync();

        Assert.Equal(PartDownloadOutcome.Completada, result.Outcome);
        Assert.Equal(new long?[] { null, 120_000 }, _server.RequestedRanges);
        Assert.Equal(new[] { TimeSpan.FromSeconds(5) }, _delayer.Delays);
        Assert.Equal(_data, File.ReadAllBytes(FinalPath));
    }

    [Fact]
    public async Task Download_ErroresSinAvanzar_ReintentaTresVecesConBackoffYFalla()
    {
        _server.Override = (_, _) => FakeFileServer.Status(HttpStatusCode.ServiceUnavailable);

        var result = await DownloadAsync();

        Assert.Equal(PartDownloadOutcome.Fallida, result.Outcome);
        Assert.Equal(4, _server.RequestCount);
        Assert.Equal(new[] { TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(30), TimeSpan.FromMinutes(2) }, _delayer.Delays);
        Assert.Contains("503", result.Error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Download_ExcepcionDeRed_SeReintenta()
    {
        _server.Override = (i, _) => i < 2 ? throw new HttpRequestException("sin internet") : null;

        var result = await DownloadAsync();

        Assert.Equal(PartDownloadOutcome.Completada, result.Outcome);
        Assert.Equal(2, _delayer.Delays.Count);
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.Gone)]
    public async Task Download_ErrorDefinitivo_NoReintenta(HttpStatusCode status)
    {
        _server.Override = (_, _) => FakeFileServer.Status(status);

        var result = await DownloadAsync();

        Assert.Equal(PartDownloadOutcome.Fallida, result.Outcome);
        Assert.Equal(1, _server.RequestCount);
        Assert.Empty(_delayer.Delays);
    }

    [Fact]
    public async Task Download_HashIncorrectoUnaVez_BorraYBajaDeNuevo()
    {
        var corrupt = (byte[])_data.Clone();
        corrupt[1234] ^= 0xFF;
        _server.Override = (i, _) => i == 0 ? FakeFileServer.Full(corrupt) : null;

        var result = await DownloadAsync();

        Assert.Equal(PartDownloadOutcome.Completada, result.Outcome);
        Assert.Equal(new long?[] { null, null }, _server.RequestedRanges);
        Assert.Equal(_data, File.ReadAllBytes(FinalPath));
    }

    [Fact]
    public async Task Download_HashIncorrectoDosVeces_ErrorYNoDejaArchivos()
    {
        var corrupt = (byte[])_data.Clone();
        corrupt[0] ^= 0xFF;
        _server.Content = corrupt;

        var result = await DownloadAsync();

        Assert.Equal(PartDownloadOutcome.HashIncorrecto, result.Outcome);
        Assert.Equal(2, _server.RequestCount);
        Assert.False(File.Exists(FinalPath));
        Assert.False(File.Exists(PartPath));
    }

    [Fact]
    public async Task Download_ArchivoFinalYaCorrecto_NoDescargaNada()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FinalPath)!);
        File.WriteAllBytes(FinalPath, _data);

        var result = await DownloadAsync();

        Assert.Equal(PartDownloadOutcome.YaExistia, result.Outcome);
        Assert.Equal(0, _server.RequestCount);
    }

    [Fact]
    public async Task Download_ArchivoFinalCorrupto_LoReemplaza()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FinalPath)!);
        File.WriteAllBytes(FinalPath, _data[..1000]);

        var result = await DownloadAsync();

        Assert.Equal(PartDownloadOutcome.Completada, result.Outcome);
        Assert.Equal(_data, File.ReadAllBytes(FinalPath));
    }

    [Fact]
    public async Task Download_PartYaCompleta_SoloVerificaYRenombra()
    {
        WritePartial(Size);

        var result = await DownloadAsync();

        Assert.Equal(PartDownloadOutcome.Completada, result.Outcome);
        Assert.Equal(0, _server.RequestCount);
    }

    [Fact]
    public async Task Download_PartMasGrandeQueLoEsperado_ReiniciaDesdeCero()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FinalPath)!);
        File.WriteAllBytes(PartPath, new byte[Size + 10]);

        var result = await DownloadAsync();

        Assert.Equal(PartDownloadOutcome.Completada, result.Outcome);
        Assert.Equal(new long?[] { null }, _server.RequestedRanges);
    }

    [Fact]
    public async Task Download_SinTamanioNiHash_PartCompletaRespondida416_SeDaPorTerminada()
    {
        WritePartial(Size);
        var part = new ManifestPart { Url = "https://example.com/a.bin" };

        var result = await DownloadAsync(part);

        Assert.Equal(PartDownloadOutcome.Completada, result.Outcome);
        Assert.Equal(new long?[] { Size }, _server.RequestedRanges);
        Assert.Equal(_data, File.ReadAllBytes(FinalPath));
    }

    [Fact]
    public async Task Download_ServidorColgado_CortaPorInactividadYReintenta()
    {
        _server.Override = (i, _) => i == 0 ? FakeFileServer.Hanging() : null;

        var result = await DownloadAsync(options: Options() with { StallTimeout = TimeSpan.FromMilliseconds(200) });

        Assert.Equal(PartDownloadOutcome.Completada, result.Outcome);
        Assert.Single(_delayer.Delays);
    }

    [Fact]
    public async Task Download_Cancelado_LanzaYConservaElPart()
    {
        using var cts = new CancellationTokenSource();
        var progress = new SyncProgress(p =>
        {
            if (p.BytesDownloaded > 0)
            {
                cts.Cancel();
            }
        });
        _server.Override = (i, _) => i == 0 ? FakeFileServer.CutAfter(FakeFileServer.Full(_data), 64_000) : null;

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => CreateDownloader().DownloadAsync(Part(), FinalPath, progress, cts.Token));

        Assert.True(File.Exists(PartPath));
        Assert.False(File.Exists(FinalPath));
    }

    [Fact]
    public async Task Download_UrlHttp_NoHacePeticion()
    {
        var result = await DownloadAsync(Part() with { Url = "http://example.com/a" }, Options() with { RequireHttps = true });

        Assert.Equal(PartDownloadOutcome.Fallida, result.Outcome);
        Assert.Equal(0, _server.RequestCount);
    }

    [Fact]
    public async Task Download_ReportaProgresoHasta100PorCiento()
    {
        var reports = new List<DownloadProgress>();

        await CreateDownloader().DownloadAsync(Part(), FinalPath, new SyncProgress(reports.Add), CancellationToken.None);

        var lastDownload = reports.Last(r => r.Phase == DownloadPhase.Descargando);
        Assert.Equal(Size, lastDownload.BytesDownloaded);
        Assert.Equal(100.0, lastDownload.Percent);
        Assert.Contains(reports, r => r.Phase == DownloadPhase.Verificando);
    }

    private Task<PartDownloadResult> DownloadAsync(ManifestPart? part = null, PartDownloaderOptions? options = null)
    {
        return CreateDownloader(options).DownloadAsync(part ?? Part(), FinalPath, null, CancellationToken.None);
    }

    private PartDownloader CreateDownloader(PartDownloaderOptions? options = null)
    {
        return new PartDownloader(_http, options ?? Options(), _delayer, TimeProvider.System, _log);
    }

    private static PartDownloaderOptions Options() => new() { BufferSize = 16 * 1024 };

    private ManifestPart Part() => new()
    {
        Url = "https://github.com/devMathiuX/Aifos/releases/download/v1/pack.7z.001",
        Size = Size,
        Sha256 = TestData.Sha256Hex(_data),
    };

    private void WritePartial(int length, bool corrupt = false)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FinalPath)!);
        var bytes = _data[..length];
        if (corrupt)
        {
            bytes[0] ^= 0xFF;
        }

        File.WriteAllBytes(PartPath, bytes);
    }
}
