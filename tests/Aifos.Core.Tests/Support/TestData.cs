using System.Security.Cryptography;

namespace Aifos.Core.Tests.Support;

public static class TestData
{
    /// <summary>Bytes pseudoaleatorios reproducibles.</summary>
    public static byte[] RandomBytes(int length, int seed = 42)
    {
        var data = new byte[length];
        new Random(seed).NextBytes(data);
        return data;
    }

    public static string Sha256Hex(byte[] data) => Convert.ToHexStringLower(SHA256.HashData(data));
}
