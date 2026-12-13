using Aifos.Core.Download;
using Aifos.Core.Extract;
using Aifos.Core.Logging;
using Aifos.Core.Manifest;
using Aifos.Core.Services;
using Aifos.Core.State;
using Aifos.Core.Storage;

namespace Aifos.App;

/// <summary>Arma todos los servicios de Core (inyección de dependencias a mano).</summary>
internal sealed class AppServices : IAsyncDisposable
{
    private readonly HttpClient _manifestHttp;
    private readonly HttpClient _downloadHttp;

    private AppServices(AppPaths paths, IAppLog log)
    {
        Paths = paths;
        Log = log;
        var time = TimeProvider.System;

        _manifestHttp = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        _manifestHttp.DefaultRequestHeaders.UserAgent.ParseAdd("Aifos/1.0");
        _downloadHttp = DownloadHttpClient.Create();

        var settingsStore = new SettingsStore(paths, log, time);
        var states = new ItemStateStore(paths, log, time);
        var links = new UserLinksStore(paths, log, time);
        var manifest = new ManifestService(_manifestHttp, new ManifestCache(paths, log), log);
        var downloader = new PartDownloader(_downloadHttp, new PartDownloaderOptions(), TaskDelayer.Instance, time, log);
        var extractor = new Extractor(log);
        var space = new DiskSpaceChecker(DriveSpaceProvider.Instance);

        Controller = new AifosController(
            settingsStore,
            states,
            links,
            manifest,
            settings => new DownloadQueue(new ItemProcessor(downloader, extractor, space, settings, log), states, settings, log),
            log);
    }

    public AppPaths Paths { get; }

    public IAppLog Log { get; }

    public AifosController Controller { get; }

    public static AppServices Create(AppPaths paths, IAppLog log)
    {
        paths.EnsureRootExists();
        return new AppServices(paths, log);
    }

    public async ValueTask DisposeAsync()
    {
        await Controller.DisposeAsync().ConfigureAwait(false);
        _manifestHttp.Dispose();
        _downloadHttp.Dispose();
    }
}
