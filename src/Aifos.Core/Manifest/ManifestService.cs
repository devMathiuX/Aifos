using System.Text;
using Aifos.Core.Logging;

namespace Aifos.Core.Manifest;

/// <summary>
/// Baja el manifest remoto, lo valida y lo guarda en caché.
/// Si la red falla o el manifest es inválido, loguea el error y conserva el último válido.
/// </summary>
public sealed class ManifestService : IManifestService
{
    /// <summary>Un manifest razonable pesa unos KB; este tope evita bajar algo gigante por error.</summary>
    public const int MaxManifestBytes = 5 * 1024 * 1024;

    private readonly HttpClient _http;
    private readonly ManifestCache _cache;
    private readonly IAppLog _log;

    public ManifestService(HttpClient http, ManifestCache cache, IAppLog log)
    {
        ArgumentNullException.ThrowIfNull(http);
        ArgumentNullException.ThrowIfNull(cache);
        ArgumentNullException.ThrowIfNull(log);
        _http = http;
        _cache = cache;
        _log = log;
    }

    public ManifestDocument? LoadCached() => _cache.Load();

    public async Task<ManifestLoadResult> RefreshAsync(Uri manifestUrl, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(manifestUrl);
        if (!ManifestRules.IsValidHttpsUrl(manifestUrl.OriginalString))
        {
            return FallBackToCache([$"La URL del manifest tiene que ser https://: {manifestUrl}"]);
        }

        string json;
        try
        {
            json = await DownloadTextAsync(manifestUrl, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or OperationCanceledException or InvalidDataException)
        {
            _log.LogWarning($"No se pudo bajar el manifest de {manifestUrl}.", ex);
            return FallBackToCache([$"No se pudo bajar el manifest: {ex.Message}"]);
        }

        var parsed = ManifestParser.Parse(json);
        if (!parsed.IsValid)
        {
            _log.LogError($"El manifest de {manifestUrl} es inválido: {string.Join(" | ", parsed.Errors)}");
            return FallBackToCache(parsed.Errors);
        }

        _cache.Save(json);
        _log.LogInfo($"Manifest actualizado: {parsed.Document!.Items.Count} ítems.");
        return new ManifestLoadResult { Document = parsed.Document };
    }

    private ManifestLoadResult FallBackToCache(IReadOnlyList<string> errors)
    {
        return new ManifestLoadResult { Document = _cache.Load(), FromCache = true, Errors = errors };
    }

    private async Task<string> DownloadTextAsync(Uri url, CancellationToken cancellationToken)
    {
        using var response = await _http
            .GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
            .ConfigureAwait(false);
        response.EnsureSuccessStatusCode();

        if (response.Content.Headers.ContentLength > MaxManifestBytes)
        {
            throw new InvalidDataException($"El manifest supera el máximo de {MaxManifestBytes} bytes.");
        }

        var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        await using (stream.ConfigureAwait(false))
        {
            using var buffer = new MemoryStream();
            var chunk = new byte[81920];
            int read;
            while ((read = await stream.ReadAsync(chunk, cancellationToken).ConfigureAwait(false)) > 0)
            {
                if (buffer.Length + read > MaxManifestBytes)
                {
                    throw new InvalidDataException($"El manifest supera el máximo de {MaxManifestBytes} bytes.");
                }

                buffer.Write(chunk, 0, read);
            }

            return Encoding.UTF8.GetString(buffer.GetBuffer(), 0, (int)buffer.Length);
        }
    }
}
