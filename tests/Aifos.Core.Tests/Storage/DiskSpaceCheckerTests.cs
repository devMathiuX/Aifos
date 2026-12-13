using Aifos.Core.Download;
using Aifos.Core.Manifest;
using Aifos.Core.Storage;
using Aifos.Core.Tests.Support;

namespace Aifos.Core.Tests.Storage;

public sealed class DiskSpaceCheckerTests : IDisposable
{
    private readonly TempFolder _temp = new();

    public void Dispose() => _temp.Dispose();

    [Fact]
    public void RequiredBytes_SinNadaBajado_PartesMasExtraidoMasCincoPorCiento()
    {
        var layout = Layout(Item(extract: true));

        // (1000 + 500 + 3000) * 1,05
        Assert.Equal(4725, DiskSpaceChecker.RequiredBytes(layout));
    }

    [Fact]
    public void RequiredBytes_SinExtraer_NoSumaExtractedSize()
    {
        var item = Item(extract: false) with { Parts = [Item(true).Parts[0]] };

        Assert.Equal(1050, DiskSpaceChecker.RequiredBytes(Layout(item)));
    }

    [Fact]
    public void RequiredBytes_DescontaPartesTerminadasYLoYaBajado()
    {
        var layout = Layout(Item(extract: true));
        Directory.CreateDirectory(layout.VolumesFolder);
        File.WriteAllBytes(layout.PartPaths[0], new byte[1000]);
        File.WriteAllBytes(PartFiles.PartPathFor(layout.PartPaths[1]), new byte[200]);

        // (0 + 300 + 3000) * 1,05
        Assert.Equal(3465, DiskSpaceChecker.RequiredBytes(layout));
    }

    [Theory]
    [InlineData(4725, true)]
    [InlineData(4724, false)]
    public void Check_ComparaConElEspacioLibre(long available, bool enough)
    {
        var check = new DiskSpaceChecker(new FakeDiskSpace(available)).Check(Layout(Item(extract: true)));

        Assert.Equal(enough, check.HasEnoughSpace);
    }

    private ItemLayout Layout(ManifestItem item) => new(_temp.Path, item);

    private static ManifestItem Item(bool extract) => new()
    {
        Id = "pack",
        Name = "Pack",
        Version = 1,
        Extract = extract,
        DestFolder = "Pack",
        ExtractedSize = 3000,
        Parts =
        [
            new ManifestPart { Url = "https://example.com/pack.7z.001", Size = 1000, Sha256 = Samples.Sha },
            new ManifestPart { Url = "https://example.com/pack.7z.002", Size = 500, Sha256 = Samples.Sha },
        ],
    };
}
