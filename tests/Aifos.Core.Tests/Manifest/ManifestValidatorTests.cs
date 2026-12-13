using Aifos.Core.Manifest;
using Aifos.Core.Tests.Support;

namespace Aifos.Core.Tests.Manifest;

public class ManifestValidatorTests
{
    [Fact]
    public void Validate_ItemCorrecto_SinErrores()
    {
        Assert.Empty(ManifestValidator.Validate(Samples.Document(Samples.Item())));
    }

    [Fact]
    public void Validate_IdsRepetidos_Error()
    {
        var doc = Samples.Document(Samples.Item("a", "A"), Samples.Item("a", "B"));

        Assert.Contains(ManifestValidator.Validate(doc), e => e.Contains("repetido", StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_DestFolderRepetidaConOtraCapitalizacion_Error()
    {
        var doc = Samples.Document(Samples.Item("a", "Mapas/Extra"), Samples.Item("b", "mapas\\extra"));

        Assert.Contains(ManifestValidator.Validate(doc), e => e.Contains("misma carpeta", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("Pack")]
    [InlineData("-pack")]
    [InlineData("pack mapas")]
    [InlineData("pack/mapas")]
    [InlineData("")]
    public void Validate_IdConFormatoInvalido_Error(string id)
    {
        var doc = Samples.Document(Samples.Item() with { Id = id });

        Assert.Contains(ManifestValidator.Validate(doc), e => e.Contains("'id'", StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_IdConPrefijoReservado_Error()
    {
        var doc = Samples.Document(Samples.Item("user-algo"));

        Assert.Contains(ManifestValidator.Validate(doc), e => e.Contains("reservado", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("..")]
    [InlineData("Mapas/../../Windows")]
    [InlineData("C:\\Windows")]
    [InlineData("/etc")]
    public void Validate_DestFolderPeligrosa_Error(string destFolder)
    {
        var doc = Samples.Document(Samples.Item(destFolder: destFolder));

        Assert.Contains(ManifestValidator.Validate(doc), e => e.Contains("destFolder", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_VersionMenorAUno_Error(int version)
    {
        var doc = Samples.Document(Samples.Item() with { Version = version });

        Assert.Contains(ManifestValidator.Validate(doc), e => e.Contains("version", StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_NombreVacio_Error()
    {
        var doc = Samples.Document(Samples.Item() with { Name = " " });

        Assert.Contains(ManifestValidator.Validate(doc), e => e.Contains("name", StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_ExtractSinExtractedSize_Error()
    {
        var doc = Samples.Document(Samples.Item() with { ExtractedSize = null });

        Assert.Contains(ManifestValidator.Validate(doc), e => e.Contains("extractedSize", StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_VariosVolumenesSinExtract_Error()
    {
        var doc = Samples.Document(Samples.Item() with { Extract = false });

        Assert.Contains(ManifestValidator.Validate(doc), e => e.Contains("varios volúmenes", StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_SinPartes_Error()
    {
        var doc = Samples.Document(Samples.Item() with { Parts = [] });

        Assert.Contains(ManifestValidator.Validate(doc), e => e.Contains("al menos una parte", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("http://example.com/a.7z.001")]
    [InlineData("ftp://example.com/a.7z.001")]
    [InlineData("https://usuario:clave@example.com/a.7z.001")]
    [InlineData("/relativa/a.7z.001")]
    [InlineData("no es una url")]
    public void Validate_UrlNoHttps_Error(string url)
    {
        var item = Samples.Item();
        item = item with { Parts = [item.Parts[0] with { Url = url }, item.Parts[1]] };

        Assert.Contains(ManifestValidator.Validate(Samples.Document(item)), e => e.Contains("https://", StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_UrlRepetida_Error()
    {
        var item = Samples.Item();
        item = item with { Parts = [item.Parts[0], item.Parts[0]] };

        Assert.Contains(ManifestValidator.Validate(Samples.Document(item)), e => e.Contains("repetida", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-5L)]
    [InlineData(2_147_483_648L)]
    public void Validate_TamanioFueraDeRango_Error(long size)
    {
        var item = Samples.Item();
        item = item with { Parts = [item.Parts[0] with { Size = size }, item.Parts[1]] };

        Assert.Contains(ManifestValidator.Validate(Samples.Document(item)), e => e.Contains("'size'", StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_TamanioJustoDebajoDe2GiB_EsValido()
    {
        var item = Samples.Item();
        item = item with { Parts = [item.Parts[0] with { Size = 2_147_483_647L }, item.Parts[1]] };

        Assert.Empty(ManifestValidator.Validate(Samples.Document(item)));
    }

    [Fact]
    public void Validate_SinSizeNiSha_DosErrores()
    {
        var item = Samples.Item();
        item = item with { Parts = [item.Parts[0] with { Size = null, Sha256 = null }, item.Parts[1]] };

        var errors = ManifestValidator.Validate(Samples.Document(item));

        Assert.Contains(errors, e => e.Contains("'size' es obligatorio", StringComparison.Ordinal));
        Assert.Contains(errors, e => e.Contains("'sha256' es obligatorio", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("...")]
    [InlineData("0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcde")]
    [InlineData("0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdeg")]
    public void Validate_ShaMalFormado_Error(string sha)
    {
        var item = Samples.Item();
        item = item with { Parts = [item.Parts[0] with { Sha256 = sha }, item.Parts[1]] };

        Assert.Contains(ManifestValidator.Validate(Samples.Document(item)), e => e.Contains("64 caracteres", StringComparison.Ordinal));
    }
}
