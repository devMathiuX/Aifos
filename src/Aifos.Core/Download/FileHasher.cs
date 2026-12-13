using System.Security.Cryptography;

namespace Aifos.Core.Download;

/// <summary>Calcula el SHA-256 de un archivo leyéndolo de a pedazos (nunca entero en memoria).</summary>
public static class FileHasher
{
    private const int BufferSize = 1024 * 1024;

    public static async Task<string> ComputeSha256Async(string path, CancellationToken cancellationToken)
    {
        var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, BufferSize, FileOptions.SequentialScan | FileOptions.Asynchronous);
        await using (stream.ConfigureAwait(false))
        {
            var hash = await SHA256.HashDataAsync(stream, cancellationToken).ConfigureAwait(false);
            return Convert.ToHexStringLower(hash);
        }
    }

    public static bool HashesMatch(string expected, string actual)
    {
        return string.Equals(expected.Trim(), actual.Trim(), StringComparison.OrdinalIgnoreCase);
    }
}
