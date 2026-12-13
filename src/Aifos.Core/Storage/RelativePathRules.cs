using System.Buffers;

namespace Aifos.Core.Storage;

/// <summary>
/// Reglas para rutas relativas que vienen de afuera (por ejemplo destFolder del manifest).
/// Se validan con reglas de Windows aunque el código corra en otro sistema,
/// para que los tests den el mismo resultado en cualquier máquina.
/// </summary>
public static class RelativePathRules
{
    private static readonly char[] Separators = ['\\', '/'];

    private static readonly SearchValues<char> InvalidChars = SearchValues.Create("<>:\"|?*");

    private static readonly HashSet<string> ReservedNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
    };

    /// <summary>
    /// Devuelve null si la ruta es una ruta relativa segura, o el motivo por el que no lo es.
    /// </summary>
    public static string? GetProblem(string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            return "no puede estar vacía";
        }

        if (relativePath[0] is '\\' or '/' || Path.IsPathRooted(relativePath))
        {
            return "tiene que ser relativa, no absoluta";
        }

        if (relativePath.AsSpan().ContainsAny(InvalidChars))
        {
            return "tiene caracteres no permitidos (< > : \" | ? *)";
        }

        if (relativePath.Any(char.IsControl))
        {
            return "tiene caracteres de control";
        }

        foreach (var segment in relativePath.Split(Separators))
        {
            var problem = GetSegmentProblem(segment);
            if (problem is not null)
            {
                return problem;
            }
        }

        return null;
    }

    public static bool IsSafe(string? relativePath) => GetProblem(relativePath) is null;

    /// <summary>Normaliza separadores y mayúsculas para comparar dos rutas relativas.</summary>
    public static string NormalizeForComparison(string relativePath)
    {
        ArgumentNullException.ThrowIfNull(relativePath);
        return relativePath.Replace('/', '\\').TrimEnd('\\').ToUpperInvariant();
    }

    private static string? GetSegmentProblem(string segment)
    {
        if (segment.Length == 0)
        {
            return "tiene separadores duplicados o al final";
        }

        if (segment is "." or "..")
        {
            return "no puede contener '.' ni '..'";
        }

        if (segment.EndsWith(' ') || segment.EndsWith('.'))
        {
            return "ninguna carpeta puede terminar en espacio o punto";
        }

        var nameWithoutExtension = segment.Split('.')[0];
        if (ReservedNames.Contains(nameWithoutExtension))
        {
            return $"'{segment}' es un nombre reservado de Windows";
        }

        return null;
    }
}
