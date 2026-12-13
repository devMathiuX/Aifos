using Aifos.Core.Storage;

namespace Aifos.Core.Tests.Support;

/// <summary>Carpeta temporal única por test que se borra al terminar.</summary>
public sealed class TempFolder : IDisposable
{
    public TempFolder()
    {
        Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "aifos-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path);
        Paths = new AppPaths(Path);
    }

    public string Path { get; }

    public AppPaths Paths { get; }

    public void Dispose()
    {
        try
        {
            Directory.Delete(Path, recursive: true);
        }
        catch (IOException)
        {
            // Si algo quedó abierto no importa: es una carpeta temporal.
        }
    }
}
