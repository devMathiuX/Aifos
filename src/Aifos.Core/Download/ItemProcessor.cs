using Aifos.Core.Extract;
using Aifos.Core.Logging;
using Aifos.Core.Manifest;
using Aifos.Core.State;
using Aifos.Core.Storage;

namespace Aifos.Core.Download;

/// <summary>
/// Pipeline de un ítem: chequeo de espacio, descarga de cada parte (con resume y SHA-256),
/// extracción si corresponde y limpieza de volúmenes según la configuración.
/// </summary>
public sealed class ItemProcessor : IItemProcessor
{
    private readonly IPartDownloader _downloader;
    private readonly IExtractor _extractor;
    private readonly DiskSpaceChecker _space;
    private readonly Func<AppSettings> _settings;
    private readonly IAppLog _log;

    public ItemProcessor(IPartDownloader downloader, IExtractor extractor, DiskSpaceChecker space, Func<AppSettings> settings, IAppLog log)
    {
        ArgumentNullException.ThrowIfNull(downloader);
        ArgumentNullException.ThrowIfNull(extractor);
        ArgumentNullException.ThrowIfNull(space);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(log);
        _downloader = downloader;
        _extractor = extractor;
        _space = space;
        _settings = settings;
        _log = log;
    }

    public async Task<ItemOutcome> ProcessAsync(ManifestItem item, Action<ItemStatus> onStatus, IProgress<ItemProgress>? progress, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(onStatus);
        var settings = _settings();
        if (string.IsNullOrWhiteSpace(settings.DownloadFolder))
        {
            return new ItemOutcome(ItemStatus.Error, "Elegí una carpeta de descargas en Configuración.");
        }

        var layout = new ItemLayout(settings.DownloadFolder, item);
        var space = _space.Check(layout);
        if (!space.HasEnoughSpace)
        {
            var message = $"Se necesitan {Bytes.Format(space.RequiredBytes)} y hay {Bytes.Format(space.AvailableBytes)} libres.";
            _log.LogWarning($"{item.Id}: {message}");
            return new ItemOutcome(ItemStatus.SinEspacio, message);
        }

        var downloadFailure = await DownloadPartsAsync(layout, onStatus, progress, cancellationToken).ConfigureAwait(false);
        if (downloadFailure is not null)
        {
            return downloadFailure;
        }

        if (item.Extract)
        {
            var extractFailure = await ExtractAsync(layout, settings, onStatus, progress, cancellationToken).ConfigureAwait(false);
            if (extractFailure is not null)
            {
                return extractFailure;
            }
        }

        _log.LogInfo($"{item.Id} v{item.Version} instalado.");
        return new ItemOutcome(ItemStatus.Instalado);
    }

    public void DeletePartialFiles(ManifestItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        var folder = _settings().DownloadFolder;
        if (string.IsNullOrWhiteSpace(folder))
        {
            return;
        }

        var layout = new ItemLayout(folder, item);
        foreach (var path in layout.PartPaths)
        {
            PartFiles.DeletePartial(path);
        }

        if (item.Extract && Directory.Exists(layout.VolumesFolder))
        {
            Directory.Delete(layout.VolumesFolder, recursive: true);
        }
    }

    private async Task<ItemOutcome?> DownloadPartsAsync(ItemLayout layout, Action<ItemStatus> onStatus, IProgress<ItemProgress>? progress, CancellationToken cancellationToken)
    {
        var item = layout.Item;
        var paths = layout.PartPaths;
        var total = item.Parts.All(p => p.Size is not null) ? item.Parts.Sum(p => p.Size!.Value) : (long?)null;
        long completedBytes = 0;
        var lastStatus = ItemStatus.Descargando;
        onStatus(lastStatus);

        for (var i = 0; i < item.Parts.Count; i++)
        {
            var index = i;
            var baseBytes = completedBytes;
            var partProgress = new InlineProgress<DownloadProgress>(p =>
            {
                var status = p.Phase == DownloadPhase.Verificando ? ItemStatus.Verificando : ItemStatus.Descargando;
                if (status != lastStatus)
                {
                    lastStatus = status;
                    onStatus(status);
                }

                progress?.Report(new ItemProgress
                {
                    ItemId = item.Id,
                    Status = status,
                    BytesDone = baseBytes + p.BytesDownloaded,
                    TotalBytes = total,
                    BytesPerSecond = p.BytesPerSecond,
                    CurrentPart = index + 1,
                    PartCount = item.Parts.Count,
                });
            });

            var result = await _downloader.DownloadAsync(item.Parts[i], paths[i], partProgress, cancellationToken).ConfigureAwait(false);
            if (!result.Succeeded)
            {
                var status = result.Outcome == PartDownloadOutcome.SinEspacio ? ItemStatus.SinEspacio : ItemStatus.Error;
                return new ItemOutcome(status, $"Parte {i + 1} de {item.Parts.Count}: {result.Error}");
            }

            completedBytes += new FileInfo(paths[i]).Length;
        }

        return null;
    }

    private async Task<ItemOutcome?> ExtractAsync(ItemLayout layout, AppSettings settings, Action<ItemStatus> onStatus, IProgress<ItemProgress>? progress, CancellationToken cancellationToken)
    {
        onStatus(ItemStatus.Extrayendo);
        var extractProgress = new InlineProgress<ExtractProgress>(p => progress?.Report(new ItemProgress
        {
            ItemId = layout.Item.Id,
            Status = ItemStatus.Extrayendo,
            BytesDone = p.BytesExtracted,
            TotalBytes = p.TotalBytes,
            PartCount = layout.Item.Parts.Count,
        }));

        var result = await _extractor.ExtractAsync(layout.PartPaths, layout.DestinationFolder, extractProgress, cancellationToken).ConfigureAwait(false);
        if (!result.Succeeded)
        {
            var status = result.Outcome == ExtractOutcome.SinEspacio ? ItemStatus.SinEspacio : ItemStatus.Error;
            return new ItemOutcome(status, result.Error);
        }

        if (settings.DeleteVolumesAfterExtract)
        {
            try
            {
                Directory.Delete(layout.VolumesFolder, recursive: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _log.LogWarning($"{layout.Item.Id}: no se pudieron borrar los volúmenes.", ex);
            }
        }

        return null;
    }
}
