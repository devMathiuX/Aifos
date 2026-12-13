using Aifos.Core.Storage;
using Aifos.Core.Tests.Support;

namespace Aifos.Core.Tests.Storage;

public class ItemLayoutTests
{
    [Fact]
    public void Layout_ItemQueSeExtrae_VolumenesEnCarpetaInterna()
    {
        var baseFolder = Path.Combine(Path.GetTempPath(), "base");
        var layout = new ItemLayout(baseFolder, Samples.Item(destFolder: "Juegos/Mapas"));

        Assert.Equal(Path.Combine(baseFolder, "Juegos", "Mapas"), layout.DestinationFolder);
        Assert.Equal(Path.Combine(baseFolder, ".aifos", "volumenes", "pack-mapas"), layout.VolumesFolder);
        Assert.Equal(Path.Combine(layout.VolumesFolder, "pack-mapas.7z.002"), layout.PartPaths[1]);
    }

    [Fact]
    public void Layout_ItemSinExtraer_ArchivoEnElDestino()
    {
        var baseFolder = Path.Combine(Path.GetTempPath(), "base");
        var item = Samples.Item() with { Extract = false, Parts = [Samples.Item().Parts[0]] };

        var layout = new ItemLayout(baseFolder, item);

        Assert.Equal(layout.DestinationFolder, layout.VolumesFolder);
    }

    [Theory]
    [InlineData("https://example.com/a/pack.7z.001", "pack.7z.001")]
    [InlineData("https://example.com/mi%20archivo.zip?x=1", "mi archivo.zip")]
    [InlineData("https://example.com/", "parte-001.bin")]
    [InlineData("https://example.com/..%2F..%2Fevil", "parte-001.bin")]
    [InlineData("https://example.com/con", "parte-001.bin")]
    public void FileNameFor_DevuelveNombreSeguro(string url, string expected)
    {
        Assert.Equal(expected, ItemLayout.FileNameFor(url, 0));
    }

    [Theory]
    [InlineData(0, "0 B")]
    [InlineData(1023, "1023 B")]
    [InlineData(1536, "1,5 KB")]
    [InlineData(3_221_225_472, "3 GB")]
    public void Bytes_Format(long bytes, string expected)
    {
        Assert.Equal(expected, Bytes.Format(bytes));
    }
}
