using Aifos.Core.Manifest;
using Aifos.Core.State;
using Aifos.Core.Storage;

namespace Aifos.Core.Tests.State;

public class UserLinkFactoryTests
{
    [Theory]
    [InlineData("https://example.com/a.zip", true)]
    [InlineData("https://example.com/a.ZIP", true)]
    [InlineData("https://example.com/a.7z", true)]
    [InlineData("https://example.com/a.7z.001", true)]
    [InlineData("https://example.com/a.zip?descarga=1", true)]
    [InlineData("https://example.com/a.exe", false)]
    [InlineData("https://example.com/a.iso", false)]
    [InlineData("https://example.com/", false)]
    public void SuggestExtract_SegunExtension(string url, bool expected)
    {
        Assert.Equal(expected, UserLinkFactory.SuggestExtract(url));
    }

    [Fact]
    public void Create_ArmaUnItemValidoConUnaParte()
    {
        var item = UserLinkFactory.Create(" https://example.com/a.iso ", " Imagen ", null, " ABCDEF0123456789abcdef0123456789abcdef0123456789abcdef0123456789 ");

        Assert.Empty(ManifestItemValidator.Validate(item, ItemOrigin.UserLink));
        Assert.StartsWith("user-", item.Id, StringComparison.Ordinal);
        Assert.Equal("Imagen", item.Name);
        Assert.False(item.Extract);
        Assert.Equal("abcdef0123456789abcdef0123456789abcdef0123456789abcdef0123456789", item.Parts[0].Sha256);
    }

    [Theory]
    [InlineData("Mis: archivos?", "Mis_ archivos_")]
    [InlineData("..", "Link propio")]
    [InlineData("a/b\\c", "a_b_c")]
    [InlineData("   ", "Link propio")]
    [InlineData("Nombre.", "Nombre")]
    public void ToFolderName_DevuelveCarpetaSegura(string name, string expected)
    {
        var folder = UserLinkFactory.ToFolderName(name);

        Assert.Equal(expected, folder);
        Assert.True(RelativePathRules.IsSafe(folder));
    }
}
