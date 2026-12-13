using System.Text;
using Aifos.Core.Download;
using Aifos.Core.Tests.Support;

namespace Aifos.Core.Tests.Download;

public sealed class FileHasherTests : IDisposable
{
    private readonly TempFolder _temp = new();

    public void Dispose() => _temp.Dispose();

    [Fact]
    public async Task ComputeSha256_VectorConocido()
    {
        var path = Path.Combine(_temp.Path, "abc.txt");
        File.WriteAllBytes(path, Encoding.ASCII.GetBytes("abc"));

        var hash = await FileHasher.ComputeSha256Async(path, CancellationToken.None);

        Assert.Equal("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", hash);
    }

    [Theory]
    [InlineData("ABCDEF", "abcdef", true)]
    [InlineData(" abcdef ", "abcdef", true)]
    [InlineData("abcdef", "abcdee", false)]
    public void HashesMatch_IgnoraMayusculasYEspacios(string expected, string actual, bool match)
    {
        Assert.Equal(match, FileHasher.HashesMatch(expected, actual));
    }

    [Theory]
    [InlineData(unchecked((int)0x80070070), true)]
    [InlineData(unchecked((int)0x80070027), true)]
    [InlineData(28, true)]
    [InlineData(unchecked((int)0x80070005), false)]
    public void IsDiskFull_ReconoceCodigosDeWindowsYLinux(int hresult, bool expected)
    {
        var ex = new IOException("x", hresult);

        Assert.Equal(expected, DiskFullException.IsDiskFull(ex));
    }
}
