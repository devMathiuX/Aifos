namespace Aifos.Core.Extract;

/// <summary>
/// Reemplaza la carpeta destino por la recién extraída. La versión anterior se borra
/// solo después de que la nueva quedó en su lugar; si algo falla, se restaura la anterior.
/// </summary>
internal static class FolderSwapper
{
    public static void Replace(string newContent, string destination)
    {
        var parent = Path.GetDirectoryName(destination)!;
        Directory.CreateDirectory(parent);

        if (!Directory.Exists(destination))
        {
            Directory.Move(newContent, destination);
            return;
        }

        var backup = Path.Combine(parent, $".aifos-anterior-{Path.GetFileName(destination)}-{Guid.NewGuid():N}");
        Directory.Move(destination, backup);
        try
        {
            Directory.Move(newContent, destination);
        }
        catch
        {
            Directory.Move(backup, destination);
            throw;
        }

        TryDelete(backup);
    }

    public static void TryDelete(string folder)
    {
        try
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, recursive: true);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Queda basura en una carpeta oculta; no es motivo para fallar la extracción.
        }
    }
}
