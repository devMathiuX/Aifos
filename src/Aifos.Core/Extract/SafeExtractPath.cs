namespace Aifos.Core.Extract;

/// <summary>
/// Protección contra Zip Slip: calcula la ruta final de una entrada del archivo comprimido
/// y la rechaza si queda fuera de la carpeta raíz de extracción.
/// </summary>
public static class SafeExtractPath
{
    private static StringComparison PathComparison =>
        OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    /// <summary>
    /// Devuelve la ruta absoluta donde va la entrada, o null si la entrada es peligrosa:
    /// rutas absolutas, con letra de unidad, con ':' (flujos alternativos de NTFS)
    /// o que salen de <paramref name="root"/> con "..".
    /// Las barras '\' se tratan como separadores en cualquier sistema.
    /// </summary>
    public static string? Resolve(string root, string? entryKey)
    {
        ArgumentException.ThrowIfNullOrEmpty(root);
        if (string.IsNullOrWhiteSpace(entryKey))
        {
            return null;
        }

        var normalized = entryKey.Replace('\\', '/');
        if (normalized.StartsWith('/') || normalized.Contains(':', StringComparison.Ordinal) || normalized.Any(char.IsControl))
        {
            return null;
        }

        var rootFull = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
        var candidate = Path.GetFullPath(Path.Combine(rootFull, normalized.Replace('/', Path.DirectorySeparatorChar)));
        var rootWithSeparator = rootFull + Path.DirectorySeparatorChar;

        return candidate.StartsWith(rootWithSeparator, PathComparison) ? candidate : null;
    }
}
