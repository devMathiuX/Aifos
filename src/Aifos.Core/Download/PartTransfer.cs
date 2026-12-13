using System.Buffers;
using System.Net;
using System.Net.Http.Headers;
using Aifos.Core.Logging;

namespace Aifos.Core.Download;

/// <summary>
/// Un intento de bajar (o seguir bajando) una parte a su archivo .part.
/// No reintenta: clasifica los errores en transitorios, permanentes o disco lleno
/// y deja la decisión a <see cref="PartDownloader"/>.
/// </summary>
internal sealed class PartTransfer
{
    private readonly HttpClient _http;
    private readonly PartDownloaderOptions _options;
    private readonly IAppLog _log;

    public PartTransfer(HttpClient http, PartDownloaderOptions options, IAppLog log)
    {
        _http = http;
        _options = options;
        _log = log;
    }

    public async Task RunAsync(Uri url, string partPath, long? expectedSize, ProgressReporter progress, CancellationToken cancellationToken)
    {
        var existing = File.Exists(partPath) ? new FileInfo(partPath).Length : 0;
        if (expectedSize is long size)
        {
            if (existing == size)
            {
                return;
            }

            if (existing > size)
            {
                _log.LogWarning($"{Path.GetFileName(partPath)} es más grande de lo esperado; se baja de nuevo.");
                File.Delete(partPath);
                existing = 0;
            }
        }

        using var stall = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        stall.CancelAfter(_options.StallTimeout);
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        if (existing > 0)
        {
            request.Headers.Range = new RangeHeaderValue(existing, null);
        }

        using var response = await SendAsync(request, stall.Token, cancellationToken).ConfigureAwait(false);
        EnsureFinalUrlAllowed(response);

        var resumeFrom = DecideStartOffset(response, partPath, existing, expectedSize, progress);
        if (resumeFrom is null)
        {
            return;
        }

        await CopyToFileAsync(response, partPath, resumeFrom.Value, progress, stall, cancellationToken).ConfigureAwait(false);

        var finalLength = new FileInfo(partPath).Length;
        if (expectedSize is long expected && finalLength != expected)
        {
            if (finalLength > expected)
            {
                File.Delete(partPath);
            }

            throw new TransientDownloadException($"La descarga terminó con {finalLength} bytes y se esperaban {expected}.");
        }
    }

    private async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken stallToken, CancellationToken userToken)
    {
        try
        {
            return await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, stallToken).ConfigureAwait(false);
        }
        catch (HttpRequestException ex)
        {
            throw new TransientDownloadException($"Error de red: {ex.Message}", ex);
        }
        catch (OperationCanceledException ex) when (!userToken.IsCancellationRequested)
        {
            throw new TransientDownloadException("El servidor no respondió a tiempo.", ex);
        }
    }

    private void EnsureFinalUrlAllowed(HttpResponseMessage response)
    {
        var finalUri = response.RequestMessage?.RequestUri;
        if (_options.RequireHttps && finalUri is not null && finalUri.Scheme != Uri.UriSchemeHttps)
        {
            throw new PermanentDownloadException($"El servidor redirigió a una URL que no es https: {finalUri.GetLeftPart(UriPartial.Authority)}");
        }
    }

    /// <summary>
    /// Devuelve desde qué byte escribir, o null si la parte ya está completa.
    /// Lanza si la respuesta es un error.
    /// </summary>
    private long? DecideStartOffset(HttpResponseMessage response, string partPath, long existing, long? expectedSize, ProgressReporter progress)
    {
        var status = response.StatusCode;
        if (status == HttpStatusCode.PartialContent)
        {
            var range = response.Content.Headers.ContentRange;
            if (existing == 0 || range?.From != existing)
            {
                File.Delete(partPath);
                throw new TransientDownloadException($"El servidor devolvió un rango inesperado ({range}); se reinicia la parte.");
            }

            progress.TotalBytes ??= range.Length;
            return existing;
        }

        if (status == HttpStatusCode.OK)
        {
            if (existing > 0)
            {
                _log.LogWarning($"El servidor ignoró el Range de {Path.GetFileName(partPath)} (respondió 200); se reinicia la parte.");
            }

            progress.TotalBytes ??= response.Content.Headers.ContentLength;
            return 0;
        }

        if (status == HttpStatusCode.RequestedRangeNotSatisfiable)
        {
            var total = response.Content.Headers.ContentRange?.Length ?? expectedSize;
            if (total == existing && expectedSize is null)
            {
                return null;
            }

            File.Delete(partPath);
            throw new TransientDownloadException("El servidor rechazó el rango pedido (416); se reinicia la parte.");
        }

        var code = (int)status;
        var message = $"El servidor respondió {code} {response.ReasonPhrase}.";
        var transient = code >= 500 || status is HttpStatusCode.RequestTimeout or HttpStatusCode.TooManyRequests;
        throw transient ? new TransientDownloadException(message) : new PermanentDownloadException(message);
    }

    private async Task CopyToFileAsync(HttpResponseMessage response, string partPath, long offset, ProgressReporter progress, CancellationTokenSource stall, CancellationToken userToken)
    {
        var fileOptions = new FileStreamOptions
        {
            Mode = FileMode.OpenOrCreate,
            Access = FileAccess.Write,
            Share = FileShare.Read,
            BufferSize = 0,
            Options = FileOptions.Asynchronous,
        };

        var buffer = ArrayPool<byte>.Shared.Rent(_options.BufferSize);
        try
        {
            var source = await response.Content.ReadAsStreamAsync(userToken).ConfigureAwait(false);
            await using (source.ConfigureAwait(false))
            {
                var file = OpenFile(partPath, fileOptions);
                await using (file.ConfigureAwait(false))
                {
                    file.SetLength(offset);
                    file.Position = offset;
                    var written = offset;
                    progress.Report(DownloadPhase.Descargando, written, force: true);

                    int read;
                    while ((read = await ReadAsync(source, buffer, stall, userToken).ConfigureAwait(false)) > 0)
                    {
                        await WriteAsync(file, buffer.AsMemory(0, read), userToken).ConfigureAwait(false);
                        written += read;
                        progress.Report(DownloadPhase.Descargando, written);
                    }

                    progress.Report(DownloadPhase.Descargando, written, force: true);
                }
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    private async Task<int> ReadAsync(Stream source, byte[] buffer, CancellationTokenSource stall, CancellationToken userToken)
    {
        stall.CancelAfter(_options.StallTimeout);
        try
        {
            return await source.ReadAsync(buffer.AsMemory(0, _options.BufferSize), stall.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException ex) when (!userToken.IsCancellationRequested)
        {
            throw new TransientDownloadException($"No llegaron datos en {_options.StallTimeout.TotalSeconds:0} s.", ex);
        }
        catch (Exception ex) when (ex is IOException or HttpRequestException)
        {
            throw new TransientDownloadException($"Se cortó la conexión: {ex.Message}", ex);
        }
    }

    private static FileStream OpenFile(string path, FileStreamOptions options)
    {
        try
        {
            return new FileStream(path, options);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new PermanentDownloadException($"No se pudo abrir {path}: {ex.Message}", ex);
        }
    }

    private static async Task WriteAsync(FileStream file, ReadOnlyMemory<byte> data, CancellationToken userToken)
    {
        try
        {
            await file.WriteAsync(data, userToken).ConfigureAwait(false);
        }
        catch (IOException ex) when (DiskFullException.IsDiskFull(ex))
        {
            throw new DiskFullException("No queda espacio en el disco.", ex);
        }
        catch (IOException ex)
        {
            throw new PermanentDownloadException($"Error al escribir en el disco: {ex.Message}", ex);
        }
    }
}
