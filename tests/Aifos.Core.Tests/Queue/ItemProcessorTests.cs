using Aifos.Core.Download;
using Aifos.Core.Extract;
using Aifos.Core.Manifest;
using Aifos.Core.State;
using Aifos.Core.Storage;
using Aifos.Core.Tests.Support;

namespace Aifos.Core.Tests.Queue;

/// <summary>Pipeline completo de un ítem con el descargador y el extractor reales, sobre un servidor falso.</summary>
public sealed class ItemProcessorTests : IDisposable
{
    private static readonly string FixturesDir = Path.Combine(AppContext.BaseDirectory, "Fixtures");

    private readonly TempFolder _temp = new();
    private readonly RecordingLog _log = new();
    private readonly FakeFileServer _server = new([]);
    private readonly HttpClient _http;
    private readonly FakeDiskSpace _disk = new(long.MaxValue);
    private AppSettings _settings;

    public ItemProcessorTests()
    {
        _http = new HttpClient(_server);
        _settings = new AppSettings { DownloadFolder = Path.Combine(_temp.Path, "Descargas") };
    }

    public void Dispose()
    {
        _http.Dispose();
        _server.Dispose();
        _temp.Dispose();
    }

    [Fact]
    public async Task Process_SieteZipEnTresVolumenes_BajaExtraeYBorraVolumenes()
    {
        var item = PackItem();
        var statuses = new List<ItemStatus>();

        var outcome = await CreateProcessor().ProcessAsync(item, statuses.Add, null, CancellationToken.None);

        Assert.Equal(ItemStatus.Instalado, outcome.Status);
        var dest = Path.Combine(_settings.DownloadFolder, "Mapas");
        Assert.Equal(File.ReadAllBytes(Path.Combine(FixturesDir, "datos.bin")), File.ReadAllBytes(Path.Combine(dest, "datos.bin")));
        Assert.False(Directory.Exists(new ItemLayout(_settings.DownloadFolder, item).VolumesFolder));
        Assert.Equal([ItemStatus.Descargando, ItemStatus.Verificando, ItemStatus.Descargando, ItemStatus.Verificando, ItemStatus.Descargando, ItemStatus.Verificando, ItemStatus.Extrayendo], statuses);
    }

    [Fact]
    public async Task Process_SinBorrarVolumenes_LosConserva()
    {
        _settings = _settings with { DeleteVolumesAfterExtract = false };
        var item = PackItem();

        await CreateProcessor().ProcessAsync(item, _ => { }, null, CancellationToken.None);

        Assert.All(new ItemLayout(_settings.DownloadFolder, item).PartPaths, p => Assert.True(File.Exists(p)));
    }

    [Fact]
    public async Task Process_SinEspacio_NoDescargaNada()
    {
        _disk.Available = 1000;

        var outcome = await CreateProcessor().ProcessAsync(PackItem(), _ => { }, null, CancellationToken.None);

        Assert.Equal(ItemStatus.SinEspacio, outcome.Status);
        Assert.Equal(0, _server.RequestCount);
    }

    [Fact]
    public async Task Process_ByteCorruptoUnaVez_LoVuelveABajarYExtraeBien()
    {
        var item = PackItem();
        var good = _server.ContentByPath["/v1/pack.7z.002"];
        var corrupt = (byte[])good.Clone();
        corrupt[5000] ^= 0x01;
        var served = false;
        _server.Override = (_, request) =>
        {
            if (request.RequestUri!.AbsolutePath != "/v1/pack.7z.002" || served)
            {
                return null;
            }

            served = true;
            return FakeFileServer.Full(corrupt);
        };

        var outcome = await CreateProcessor().ProcessAsync(item, _ => { }, null, CancellationToken.None);

        Assert.Equal(ItemStatus.Instalado, outcome.Status);
        Assert.Equal(4, _server.RequestCount);
    }

    [Fact]
    public async Task Process_ByteCorruptoSiempre_ErrorYNoExtraeNada()
    {
        var item = PackItem();
        var corrupt = (byte[])_server.ContentByPath["/v1/pack.7z.003"].Clone();
        corrupt[10] ^= 0x01;
        _server.ContentByPath["/v1/pack.7z.003"] = corrupt;

        var outcome = await CreateProcessor().ProcessAsync(item, _ => { }, null, CancellationToken.None);

        Assert.Equal(ItemStatus.Error, outcome.Status);
        Assert.Contains("Parte 3 de 3", outcome.Error, StringComparison.Ordinal);
        Assert.False(Directory.Exists(Path.Combine(_settings.DownloadFolder, "Mapas")));
    }

    [Fact]
    public async Task Process_SinExtraer_DejaElArchivoEnElDestino()
    {
        var data = TestData.RandomBytes(5000);
        _server.ContentByPath["/doc.pdf"] = data;
        var item = new ManifestItem
        {
            Id = "user-doc",
            Name = "Doc",
            Version = 1,
            DestFolder = "Docs",
            Parts = [new ManifestPart { Url = "https://example.com/doc.pdf" }],
        };

        var outcome = await CreateProcessor().ProcessAsync(item, _ => { }, null, CancellationToken.None);

        Assert.Equal(ItemStatus.Instalado, outcome.Status);
        Assert.Equal(data, File.ReadAllBytes(Path.Combine(_settings.DownloadFolder, "Docs", "doc.pdf")));
    }

    [Fact]
    public async Task Process_SinCarpetaDeDescargas_Error()
    {
        _settings = new AppSettings();

        var outcome = await CreateProcessor().ProcessAsync(PackItem(), _ => { }, null, CancellationToken.None);

        Assert.Equal(ItemStatus.Error, outcome.Status);
        Assert.Contains("carpeta", outcome.Error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task DeletePartialFiles_BorraLosVolumenes()
    {
        var item = PackItem();
        _settings = _settings with { DeleteVolumesAfterExtract = false };
        var processor = CreateProcessor();
        await processor.ProcessAsync(item, _ => { }, null, CancellationToken.None);

        processor.DeletePartialFiles(item);

        Assert.False(Directory.Exists(new ItemLayout(_settings.DownloadFolder, item).VolumesFolder));
    }

    private ItemProcessor CreateProcessor()
    {
        var downloader = new PartDownloader(_http, new PartDownloaderOptions { BufferSize = 8192 }, new RecordingDelayer(), TimeProvider.System, _log);
        return new ItemProcessor(downloader, new Extractor(_log), new DiskSpaceChecker(_disk), () => _settings, _log);
    }

    private ManifestItem PackItem()
    {
        var parts = new List<ManifestPart>();
        foreach (var file in Directory.GetFiles(FixturesDir, "pack.7z.0*").Order(StringComparer.Ordinal))
        {
            var bytes = File.ReadAllBytes(file);
            var path = "/v1/" + Path.GetFileName(file);
            _server.ContentByPath[path] = bytes;
            parts.Add(new ManifestPart { Url = "https://example.com" + path, Size = bytes.Length, Sha256 = TestData.Sha256Hex(bytes) });
        }

        return new ManifestItem
        {
            Id = "pack-mapas",
            Name = "Pack de mapas",
            Version = 1,
            Extract = true,
            DestFolder = "Mapas",
            ExtractedSize = 60_017,
            Parts = parts,
        };
    }
}
