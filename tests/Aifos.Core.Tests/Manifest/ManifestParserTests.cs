using Aifos.Core.Manifest;
using Aifos.Core.Tests.Support;

namespace Aifos.Core.Tests.Manifest;

public class ManifestParserTests
{
    [Fact]
    public void Parse_EjemploDelEnunciado_EsValido()
    {
        var result = ManifestParser.Parse(Samples.ValidManifestJson);

        Assert.True(result.IsValid, string.Join("\n", result.Errors));
        var item = Assert.Single(result.Document!.Items);
        Assert.Equal("pack-mapas", item.Id);
        Assert.Equal(3, item.Version);
        Assert.True(item.Extract);
        Assert.Equal(3_400_000_000, item.ExtractedSize);
        Assert.Equal(2, item.Parts.Count);
        Assert.Equal(1_992_294_400, item.Parts[0].Size);
    }

    [Fact]
    public void Parse_CamposDesconocidos_SeIgnoran()
    {
        var json = Samples.ValidManifestJson.Replace("\"schemaVersion\": 1,", "\"schemaVersion\": 1, \"comentario\": \"hola\",", StringComparison.Ordinal);

        Assert.True(ManifestParser.Parse(json).IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("null")]
    [InlineData("{ esto no es json")]
    [InlineData("[]")]
    public void Parse_TextoInvalido_DevuelveErrores(string json)
    {
        var result = ManifestParser.Parse(json);

        Assert.False(result.IsValid);
        Assert.NotEmpty(result.Errors);
    }

    [Fact]
    public void Parse_FaltaId_EsInvalido()
    {
        var json = Samples.ValidManifestJson.Replace("\"id\": \"pack-mapas\",", string.Empty, StringComparison.Ordinal);

        var result = ManifestParser.Parse(json);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Contains("JSON inválido", StringComparison.Ordinal));
    }

    [Fact]
    public void Parse_IdNull_EsInvalido()
    {
        var json = Samples.ValidManifestJson.Replace("\"id\": \"pack-mapas\"", "\"id\": null", StringComparison.Ordinal);

        Assert.False(ManifestParser.Parse(json).IsValid);
    }

    [Fact]
    public void Parse_FaltaItems_EsInvalido()
    {
        Assert.False(ManifestParser.Parse("""{ "schemaVersion": 1 }""").IsValid);
    }

    [Fact]
    public void Parse_ListaVacia_EsValido()
    {
        Assert.True(ManifestParser.Parse("""{ "schemaVersion": 1, "items": [] }""").IsValid);
    }

    [Fact]
    public void Parse_SchemaVersionDesconocido_EsInvalido()
    {
        var json = Samples.ValidManifestJson.Replace("\"schemaVersion\": 1", "\"schemaVersion\": 2", StringComparison.Ordinal);

        var result = ManifestParser.Parse(json);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Contains("schemaVersion", StringComparison.Ordinal));
    }

    [Fact]
    public void Parse_ConBomInicial_EsValido()
    {
        Assert.True(ManifestParser.Parse("\uFEFF" + Samples.ValidManifestJson).IsValid);
    }
}
