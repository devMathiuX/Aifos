using System.IO.Compression;
using System.Text;
using Aifos.Core.Extract;
using Aifos.Core.Tests.Support;

namespace Aifos.Core.Tests.Extract;

public sealed class ExtractorTests : IDisposable
{
    private static readonly string FixturesDir = Path.Combine(AppContext.BaseDirectory, "Fixtures");

    private readonly TempFolder _temp = new();
    private readonly RecordingLog _log = new();

    private string Destination => Path.Combine(_temp.Path, "Descargas", "Mapas");

    public void Dispose() => _temp.Dispose();

    [Theory]
    [InlineData("pack.7z")]
    [InlineData("pack.zip")]
    public async Task Extract_MultiVolumenReal_ExtraeTodo(string baseName)
    {
        var result = await ExtractAsync(Volumes(baseName));

        Assert.Equal(ExtractOutcome.Extraido, result.Outcome);
        AssertExpectedContent(Destination);
    }

    [Fact]
    public async Task Extract_ZipSimple_ExtraeTodo()
    {
        var result = await ExtractAsync([Fixture("simple.zip")]);

        Assert.Equal(ExtractOutcome.Extraido, result.Outcome);
        AssertExpectedContent(Destination);
    }

    [Fact]
    public async Task Extract_NoDejaCarpetasTemporales()
    {
        await ExtractAsync(Volumes("pack.7z"));

        Assert.Equal(["Mapas"], Directory.GetDirectories(Path.GetDirectoryName(Destination)!).Select(Path.GetFileName));
    }

    [Fact]
    public async Task Extract_VersionAnterior_SeReemplazaAlTerminar()
    {
        Directory.CreateDirectory(Destination);
        File.WriteAllText(Path.Combine(Destination, "viejo.txt"), "versión 1");

        var result = await ExtractAsync(Volumes("pack.7z"));

        Assert.Equal(ExtractOutcome.Extraido, result.Outcome);
        Assert.False(File.Exists(Path.Combine(Destination, "viejo.txt")));
        AssertExpectedContent(Destination);
    }

    [Fact]
    public async Task Extract_VolumenCorrupto_FallaYNoTocaLaVersionAnterior()
    {
        Directory.CreateDirectory(Destination);
        File.WriteAllText(Path.Combine(Destination, "viejo.txt"), "versión 1");
        var volumes = CopyVolumesToTemp("pack.7z");
        var bytes = File.ReadAllBytes(volumes[1]);
        for (var i = 100; i < 2000; i++)
        {
            bytes[i] ^= 0x5A;
        }

        File.WriteAllBytes(volumes[1], bytes);

        var result = await ExtractAsync(volumes);

        Assert.NotEqual(ExtractOutcome.Extraido, result.Outcome);
        Assert.Equal("versión 1", File.ReadAllText(Path.Combine(Destination, "viejo.txt")));
        Assert.Single(Directory.GetDirectories(Path.GetDirectoryName(Destination)!));
    }

    [Fact]
    public async Task Extract_FaltaUnVolumen_Falla()
    {
        var result = await ExtractAsync([Fixture("pack.7z.001"), Path.Combine(_temp.Path, "no-existe.7z.002")]);

        Assert.Equal(ExtractOutcome.Fallido, result.Outcome);
    }

    [Theory]
    [InlineData("../../fuera.txt")]
    [InlineData("..\\..\\fuera.txt")]
    [InlineData("sub/../../fuera.txt")]
    [InlineData("/tmp/aifos-absoluta.txt")]
    [InlineData("C:/Windows/aifos.txt")]
    public async Task Extract_ZipMalicioso_NoEscribeNadaFueraNiDentro(string evilKey)
    {
        var zip = Path.Combine(_temp.Path, "malo.zip");
        using (var archive = ZipFile.Open(zip, ZipArchiveMode.Create))
        {
            WriteEntry(archive, "normal.txt", "inofensivo");
            WriteEntry(archive, evilKey, "malicioso");
        }

        var result = await ExtractAsync([zip]);

        Assert.Equal(ExtractOutcome.Inseguro, result.Outcome);
        Assert.False(Directory.Exists(Destination));
        Assert.False(File.Exists(Path.Combine(_temp.Path, "fuera.txt")));
        Assert.Empty(Directory.GetFiles(_temp.Path, "*.txt", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task Extract_Cancelado_LanzaYNoDejaNada()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => new Extractor(_log).ExtractAsync(Volumes("pack.7z"), Destination, null, cts.Token));

        Assert.False(Directory.Exists(Destination));
    }

    [Fact]
    public async Task Extract_CanceladoAMitad_BorraLaTemporal()
    {
        using var cts = new CancellationTokenSource();
        var progress = new CallbackProgress<ExtractProgress>(_ => cts.Cancel());

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => new Extractor(_log).ExtractAsync(Volumes("pack.7z"), Destination, progress, cts.Token));

        var parent = Path.GetDirectoryName(Destination)!;
        Assert.Empty(Directory.GetDirectories(parent));
    }

    [Fact]
    public async Task Extract_ReportaProgresoHastaElTotal()
    {
        var reports = new List<ExtractProgress>();

        await new Extractor(_log).ExtractAsync(Volumes("pack.7z"), Destination, new CallbackProgress<ExtractProgress>(reports.Add), CancellationToken.None);

        var last = reports[^1];
        Assert.Equal(last.TotalBytes, last.BytesExtracted);
        Assert.Equal(100.0, last.Percent);
    }

    private static void AssertExpectedContent(string folder)
    {
        Assert.Equal(File.ReadAllBytes(Fixture("datos.bin")), File.ReadAllBytes(Path.Combine(folder, "datos.bin")));
        Assert.Equal("Hola desde Aifos\n", File.ReadAllText(Path.Combine(folder, "sub", "leeme.txt")));
    }

    private static void WriteEntry(ZipArchive archive, string key, string text)
    {
        var entry = archive.CreateEntry(key);
        using var stream = entry.Open();
        stream.Write(Encoding.UTF8.GetBytes(text));
    }

    private static string Fixture(string name) => Path.Combine(FixturesDir, name);

    private static string[] Volumes(string baseName) =>
        [.. Directory.GetFiles(FixturesDir, baseName + ".0*").Order(StringComparer.Ordinal)];

    private string[] CopyVolumesToTemp(string baseName)
    {
        var folder = Path.Combine(_temp.Path, "volumenes");
        Directory.CreateDirectory(folder);
        return [.. Volumes(baseName).Select(v =>
        {
            var copy = Path.Combine(folder, Path.GetFileName(v));
            File.Copy(v, copy);
            return copy;
        })];
    }

    private Task<ExtractResult> ExtractAsync(IReadOnlyList<string> volumes) =>
        new Extractor(_log).ExtractAsync(volumes, Destination, null, CancellationToken.None);
}
