namespace Aifos.Core.Storage;

/// <summary>
/// Rutas de los archivos locales de la app. Por defecto viven en %LocalAppData%\Aifos\.
/// La raíz es inyectable para que los tests usen una carpeta temporal.
/// </summary>
public sealed class AppPaths
{
    public AppPaths(string root)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(root);
        Root = Path.GetFullPath(root);
    }

    public string Root { get; }

    public string SettingsFile => Path.Combine(Root, "settings.json");

    public string ItemStatesFile => Path.Combine(Root, "items-state.json");

    public string UserLinksFile => Path.Combine(Root, "user-links.json");

    public string ManifestCacheFile => Path.Combine(Root, "manifest-cache.json");

    public string LogsFolder => Path.Combine(Root, "logs");

    public static AppPaths CreateDefault()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return new AppPaths(Path.Combine(localAppData, "Aifos"));
    }

    public void EnsureRootExists() => Directory.CreateDirectory(Root);
}
