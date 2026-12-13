namespace Aifos.Core.Manifest;

/// <summary>Límites y formatos que usan los validadores.</summary>
public static class ManifestRules
{
    /// <summary>Cada parte tiene que pesar menos de 2 GiB.</summary>
    public const long MaxPartSizeExclusive = 2L * 1024 * 1024 * 1024;

    public const int MaxIdLength = 64;

    /// <summary>Prefijo reservado para los ids de links propios, para que nunca choquen con el manifest.</summary>
    public const string UserLinkIdPrefix = "user-";

    public static bool IsValidId(string? id)
    {
        if (string.IsNullOrEmpty(id) || id.Length > MaxIdLength)
        {
            return false;
        }

        if (!IsLowerAlphaNumeric(id[0]))
        {
            return false;
        }

        return id.All(c => IsLowerAlphaNumeric(c) || c is '-' or '_');
    }

    public static bool IsValidSha256(string? hex)
    {
        return hex is { Length: 64 } && hex.All(char.IsAsciiHexDigit);
    }

    /// <summary>Solo se aceptan URLs absolutas https:// sin usuario ni contraseña embebidos.</summary>
    public static bool IsValidHttpsUrl(string? url)
    {
        return Uri.TryCreate(url, UriKind.Absolute, out var uri)
            && uri.Scheme == Uri.UriSchemeHttps
            && string.IsNullOrEmpty(uri.UserInfo)
            && !string.IsNullOrEmpty(uri.Host);
    }

    private static bool IsLowerAlphaNumeric(char c) => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c);
}
