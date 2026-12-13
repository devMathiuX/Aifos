using Aifos.Core.State;
using Aifos.Core.Tests.Support;

namespace Aifos.Core.Tests.State;

public sealed class SettingsStoreTests : IDisposable
{
    private readonly TempFolder _temp = new();
    private readonly RecordingLog _log = new();

    public void Dispose() => _temp.Dispose();

    [Fact]
    public void Load_SinArchivo_DevuelveValoresPorDefecto()
    {
        var settings = CreateStore().Load();

        Assert.Equal(AppSettings.DefaultManifestUrl, settings.ManifestUrl);
        Assert.Equal(6, settings.CheckIntervalHours);
        Assert.Equal(1, settings.Concurrency);
        Assert.True(settings.DeleteVolumesAfterExtract);
        Assert.False(settings.StartWithWindows);
        Assert.Equal(string.Empty, settings.DownloadFolder);
        Assert.Equal(UiTheme.Rosa, settings.Theme);
    }

    [Fact]
    public void SaveYLoad_IdaYVuelta_ConservaLosValores()
    {
        var original = new AppSettings
        {
            DownloadFolder = "D:\\Descargas\\Aifos",
            ManifestUrl = "https://example.com/otro.json",
            CheckIntervalHours = 12,
            Concurrency = 2,
            DeleteVolumesAfterExtract = false,
            StartWithWindows = true,
            Theme = UiTheme.Clasico,
        };

        CreateStore().Save(original);

        Assert.Equal(original, CreateStore().Load());
    }

    [Fact]
    public void Load_ValoresFueraDeRango_SeCorrigen()
    {
        _temp.Paths.EnsureRootExists();
        File.WriteAllText(_temp.Paths.SettingsFile, """
            { "manifestUrl": "http://inseguro.com/m.json", "checkIntervalHours": 0, "concurrency": 9 }
            """);

        var settings = CreateStore().Load();

        Assert.Equal(AppSettings.DefaultManifestUrl, settings.ManifestUrl);
        Assert.Equal(AppSettings.MinCheckIntervalHours, settings.CheckIntervalHours);
        Assert.Equal(AppSettings.MaxConcurrency, settings.Concurrency);
    }

    [Fact]
    public void Load_ArchivoCorrupto_LoApartaYDevuelveDefectos()
    {
        _temp.Paths.EnsureRootExists();
        File.WriteAllText(_temp.Paths.SettingsFile, "{ esto no es json");

        var settings = CreateStore().Load();

        Assert.Equal(new AppSettings(), settings);
        Assert.False(File.Exists(_temp.Paths.SettingsFile));
        Assert.Single(Directory.GetFiles(_temp.Path, "settings.json.corrupto-*"));
        Assert.Single(_log.Errors);
    }

    [Fact]
    public void Load_TemaGuardadoComoTexto_SeLee()
    {
        _temp.Paths.EnsureRootExists();
        File.WriteAllText(_temp.Paths.SettingsFile, """{ "theme": "Clasico" }""");

        Assert.Equal(UiTheme.Clasico, CreateStore().Load().Theme);
    }

    [Fact]
    public void Normalize_TemaDesconocido_VuelveARosa()
    {
        var settings = new AppSettings { Theme = (UiTheme)42 }.Normalize();

        Assert.Equal(UiTheme.Rosa, settings.Theme);
    }

    [Fact]
    public void Save_NoDejaArchivoTemporal()
    {
        CreateStore().Save(new AppSettings());

        Assert.Empty(Directory.GetFiles(_temp.Path, "*.tmp"));
    }

    private SettingsStore CreateStore() => new(_temp.Paths, _log, new FixedTimeProvider());
}
