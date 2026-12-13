using Aifos.Core.Logging;
using Aifos.Core.Manifest;

namespace Aifos.Core.Download;

/// <summary>
/// Baja una parte a "archivo.part", la retoma si ya existía, verifica el SHA-256
/// y recién ahí la renombra al nombre final.
/// - Errores de red: reintenta con las esperas de <see cref="PartDownloaderOptions.RetryDelays"/>.
///   Si en un intento se avanzó algo, el contador de reintentos vuelve a cero.
/// - Hash incorrecto: borra la parte y la baja de nuevo una vez; si vuelve a fallar, devuelve HashIncorrecto.
/// - Cancelación (pausa): lanza OperationCanceledException y deja el .part para retomar.
/// </summary>
public sealed class PartDownloader : IPartDownloader
{
    private readonly PartDownloaderOptions _options;
    private readonly IDelayer _delayer;
    private readonly TimeProvider _time;
    private readonly IAppLog _log;
    private readonly PartTransfer _transfer;

    public PartDownloader(HttpClient http, PartDownloaderOptions options, IDelayer delayer, TimeProvider time, IAppLog log)
    {
        ArgumentNullException.ThrowIfNull(http);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(delayer);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(log);
        _options = options;
        _delayer = delayer;
        _time = time;
        _log = log;
        _transfer = new PartTransfer(http, options, log);
    }

    public async Task<PartDownloadResult> DownloadAsync(ManifestPart part, string finalPath, IProgress<DownloadProgress>? progress, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(part);
        ArgumentException.ThrowIfNullOrEmpty(finalPath);

        if (!Uri.TryCreate(part.Url, UriKind.Absolute, out var url) || (_options.RequireHttps && url.Scheme != Uri.UriSchemeHttps))
        {
            return new PartDownloadResult(PartDownloadOutcome.Fallida, $"URL inválida (tiene que ser https://): {part.Url}");
        }

        var reporter = new ProgressReporter(progress, _time) { TotalBytes = part.Size };
        if (await IsAlreadyCompleteAsync(part, finalPath, reporter, cancellationToken).ConfigureAwait(false))
        {
            return new PartDownloadResult(PartDownloadOutcome.YaExistia);
        }

        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(finalPath))!);
        var partPath = PartFiles.PartPathFor(finalPath);
        var fileName = Path.GetFileName(finalPath);

        for (var attempt = 0; attempt <= _options.HashMismatchRetries; attempt++)
        {
            var failure = await TransferWithRetriesAsync(url, partPath, part.Size, reporter, cancellationToken).ConfigureAwait(false);
            if (failure is not null)
            {
                return failure;
            }

            if (await VerifyAsync(part, partPath, reporter, cancellationToken).ConfigureAwait(false))
            {
                File.Move(partPath, finalPath, overwrite: true);
                _log.LogInfo($"{fileName} descargado y verificado.");
                return new PartDownloadResult(PartDownloadOutcome.Completada);
            }

            File.Delete(partPath);
            _log.LogWarning($"{fileName}: el SHA-256 no coincide (intento {attempt + 1}); se borra la parte.");
        }

        return new PartDownloadResult(PartDownloadOutcome.HashIncorrecto, $"El SHA-256 de {fileName} no coincide con el del manifest.");
    }

    private async Task<PartDownloadResult?> TransferWithRetriesAsync(Uri url, string partPath, long? size, ProgressReporter reporter, CancellationToken cancellationToken)
    {
        var failures = 0;
        while (true)
        {
            var before = FileLength(partPath);
            try
            {
                await _transfer.RunAsync(url, partPath, size, reporter, cancellationToken).ConfigureAwait(false);
                return null;
            }
            catch (PermanentDownloadException ex)
            {
                _log.LogError($"{Path.GetFileName(partPath)}: {ex.Message}", ex);
                return new PartDownloadResult(PartDownloadOutcome.Fallida, ex.Message);
            }
            catch (DiskFullException ex)
            {
                _log.LogError($"{Path.GetFileName(partPath)}: {ex.Message}", ex);
                return new PartDownloadResult(PartDownloadOutcome.SinEspacio, ex.Message);
            }
            catch (TransientDownloadException ex)
            {
                if (FileLength(partPath) > before)
                {
                    failures = 0;
                }

                if (failures >= _options.RetryDelays.Count)
                {
                    _log.LogError($"{Path.GetFileName(partPath)}: se agotaron los reintentos. {ex.Message}", ex);
                    return new PartDownloadResult(PartDownloadOutcome.Fallida, ex.Message);
                }

                var delay = _options.RetryDelays[failures++];
                _log.LogWarning($"{Path.GetFileName(partPath)}: {ex.Message} Reintento {failures} en {delay.TotalSeconds:0} s.");
                reporter.Report(DownloadPhase.Reintentando, FileLength(partPath), force: true);
                reporter.ResetSpeed();
                await _delayer.DelayAsync(delay, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    private async Task<bool> IsAlreadyCompleteAsync(ManifestPart part, string finalPath, ProgressReporter reporter, CancellationToken cancellationToken)
    {
        if (!File.Exists(finalPath))
        {
            return false;
        }

        if (await VerifyAsync(part, finalPath, reporter, cancellationToken).ConfigureAwait(false))
        {
            return true;
        }

        _log.LogWarning($"{Path.GetFileName(finalPath)} ya existía pero no coincide con el manifest; se baja de nuevo.");
        File.Delete(finalPath);
        return false;
    }

    /// <summary>Verifica tamaño (si se conoce) y SHA-256 (si se conoce).</summary>
    private static async Task<bool> VerifyAsync(ManifestPart part, string path, ProgressReporter reporter, CancellationToken cancellationToken)
    {
        var length = FileLength(path);
        reporter.Report(DownloadPhase.Verificando, length, force: true);
        if (part.Size is long size && length != size)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(part.Sha256))
        {
            return true;
        }

        var actual = await FileHasher.ComputeSha256Async(path, cancellationToken).ConfigureAwait(false);
        return FileHasher.HashesMatch(part.Sha256, actual);
    }

    private static long FileLength(string path)
    {
        var info = new FileInfo(path);
        return info.Exists ? info.Length : 0;
    }
}
