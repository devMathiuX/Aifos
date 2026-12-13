using Aifos.Core.Extract;
using Aifos.Core.Tests.Support;

namespace Aifos.Core.Tests.Extract;

public sealed class SafeExtractPathTests : IDisposable
{
    private readonly TempFolder _temp = new();

    public void Dispose() => _temp.Dispose();

    [Theory]
    [InlineData("archivo.txt")]
    [InlineData("sub/archivo.txt")]
    [InlineData("sub\\archivo.txt")]
    [InlineData("sub/../archivo.txt")]
    [InlineData("./archivo.txt")]
    public void Resolve_RutasNormales_QuedanDentro(string key)
    {
        var resolved = SafeExtractPath.Resolve(_temp.Path, key);

        Assert.NotNull(resolved);
        Assert.StartsWith(_temp.Path + Path.DirectorySeparatorChar, resolved, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("..")]
    [InlineData("../fuera.txt")]
    [InlineData("..\\..\\fuera.txt")]
    [InlineData("sub/../../fuera.txt")]
    [InlineData("/etc/passwd")]
    [InlineData("\\Windows\\win.ini")]
    [InlineData("C:\\Windows\\win.ini")]
    [InlineData("C:archivo.txt")]
    [InlineData("archivo.txt:oculto")]
    [InlineData("\\\\servidor\\share\\x")]
    public void Resolve_RutasPeligrosas_Null(string? key)
    {
        Assert.Null(SafeExtractPath.Resolve(_temp.Path, key));
    }

    [Fact]
    public void Resolve_CarpetaHermanaConMismoPrefijo_Null()
    {
        // "Mapas2" empieza igual que "Mapas" pero está afuera.
        var root = Path.Combine(_temp.Path, "Mapas");

        Assert.Null(SafeExtractPath.Resolve(root, "../Mapas2/x.txt"));
    }
}
