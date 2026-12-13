using System.Globalization;

namespace Aifos.Core.Storage;

/// <summary>Formatea tamaños para mostrar en español (1,5 GB, 300 MB...).</summary>
public static class Bytes
{
    private static readonly string[] Units = ["B", "KB", "MB", "GB", "TB"];

    public static string Format(long bytes)
    {
        double value = bytes;
        var unit = 0;
        while (Math.Abs(value) >= 1024 && unit < Units.Length - 1)
        {
            value /= 1024;
            unit++;
        }

        // Coma decimal sin depender de la configuración regional instalada.
        var number = value.ToString(unit == 0 ? "0" : "0.#", CultureInfo.InvariantCulture).Replace('.', ',');
        return $"{number} {Units[unit]}";
    }
}
