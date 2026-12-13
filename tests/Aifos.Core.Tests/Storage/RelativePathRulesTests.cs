using Aifos.Core.Storage;

namespace Aifos.Core.Tests.Storage;

public class RelativePathRulesTests
{
    [Theory]
    [InlineData("Mapas")]
    [InlineData("Juegos/Mapas")]
    [InlineData("Juegos\\Mapas v2")]
    [InlineData("pack.mapas")]
    [InlineData("Consola")]
    public void IsSafe_RutasRelativasNormales_True(string path)
    {
        Assert.True(RelativePathRules.IsSafe(path), RelativePathRules.GetProblem(path));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("..")]
    [InlineData(".")]
    [InlineData("a/../b")]
    [InlineData("..\\..\\Windows")]
    [InlineData("C:\\Windows")]
    [InlineData("C:Windows")]
    [InlineData("\\Windows")]
    [InlineData("/etc")]
    [InlineData("\\\\servidor\\compartido")]
    [InlineData("a//b")]
    [InlineData("a/")]
    [InlineData("CON")]
    [InlineData("datos/nul.txt")]
    [InlineData("carpeta.")]
    [InlineData("carpeta ")]
    [InlineData("a?b")]
    [InlineData("a*b")]
    [InlineData("a\tb")]
    public void IsSafe_RutasPeligrosasOInvalidas_False(string? path)
    {
        Assert.False(RelativePathRules.IsSafe(path));
    }

    [Fact]
    public void NormalizeForComparison_IgnoraSeparadorYMayusculas()
    {
        Assert.Equal(
            RelativePathRules.NormalizeForComparison("Juegos/Mapas"),
            RelativePathRules.NormalizeForComparison("juegos\\MAPAS"));
    }
}
