namespace Aifos.Core.Storage;

/// <summary>Espacio libre de un disco. Es una interfaz para poder simular "disco lleno" en los tests.</summary>
public interface IDiskSpaceProvider
{
    /// <summary>Bytes libres disponibles para el usuario en el disco que contiene <paramref name="path"/>.</summary>
    long GetAvailableFreeSpace(string path);
}

/// <summary>Implementación real con <see cref="DriveInfo"/>.</summary>
public sealed class DriveSpaceProvider : IDiskSpaceProvider
{
    public static readonly DriveSpaceProvider Instance = new();

    public long GetAvailableFreeSpace(string path)
    {
        var root = Path.GetPathRoot(Path.GetFullPath(path));
        if (string.IsNullOrEmpty(root))
        {
            throw new ArgumentException($"No se pudo determinar el disco de {path}.", nameof(path));
        }

        return new DriveInfo(root).AvailableFreeSpace;
    }
}
