using System.Text;
using Aifos.Core.Manifest;

namespace Aifos.Core.State;

/// <summary>Arma el <see cref="ManifestItem"/> de un link propio a partir de lo que escribe el usuario.</summary>
public static class UserLinkFactory
{
    private static readonly string[] ExtractableExtensions = [".zip", ".7z", ".7z.001", ".zip.001"];

    /// <summary>
    /// Decide si conviene extraer según la extensión del archivo de la URL.
    /// El usuario puede cambiarlo después en el formulario.
    /// </summary>
    public static bool SuggestExtract(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            return false;
        }

        var fileName = Uri.UnescapeDataString(uri.Segments[^1]);
        return ExtractableExtensions.Any(ext => fileName.EndsWith(ext, StringComparison.OrdinalIgnoreCase));
    }

    /// <param name="url">URL directa https://.</param>
    /// <param name="name">Nombre que ve el usuario.</param>
    /// <param name="extract">Si es null, se decide por la extensión.</param>
    /// <param name="sha256">Opcional.</param>
    /// <param name="newId">Generador del sufijo del id (inyectable para tests).</param>
    public static ManifestItem Create(string url, string name, bool? extract, string? sha256, Func<string>? newId = null)
    {
        ArgumentNullException.ThrowIfNull(url);
        ArgumentNullException.ThrowIfNull(name);
        newId ??= () => Guid.NewGuid().ToString("N")[..12];
        var trimmedName = name.Trim();
        var cleanSha = string.IsNullOrWhiteSpace(sha256) ? null : sha256.Trim().ToLowerInvariant();

        return new ManifestItem
        {
            Id = ManifestRules.UserLinkIdPrefix + newId(),
            Name = trimmedName,
            Version = 1,
            Extract = extract ?? SuggestExtract(url),
            DestFolder = ToFolderName(trimmedName),
            Parts = [new ManifestPart { Url = url.Trim(), Sha256 = cleanSha }],
        };
    }

    /// <summary>Convierte un nombre libre en un nombre de carpeta seguro para Windows.</summary>
    public static string ToFolderName(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        var builder = new StringBuilder(name.Length);
        foreach (var c in name)
        {
            var invalid = char.IsControl(c) || c is '<' or '>' or ':' or '"' or '|' or '?' or '*' or '/' or '\\';
            builder.Append(invalid ? '_' : c);
        }

        var folder = builder.ToString().Trim().TrimEnd('.').Trim();
        if (folder.Length > 80)
        {
            folder = folder[..80].TrimEnd('.', ' ');
        }

        return folder.Length == 0 || folder.All(c => c == '.') ? "Link propio" : folder;
    }
}
