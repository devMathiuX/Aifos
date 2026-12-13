using System.Net;
using System.Net.Http.Headers;

namespace Aifos.Core.Download;

/// <summary>
/// Crea el HttpClient para descargas grandes.
/// - Sigue redirects (GitHub Releases redirige a otro host). .NET conserva el header Range
///   al redirigir (solo quita Authorization) y nunca sigue un redirect de https a http.
/// - Sin descompresión automática: con Range, los bytes tienen que ser los del archivo tal cual.
/// - Sin timeout global (una parte de 1,9 GB tarda); los cuelgues se detectan con StallTimeout.
/// </summary>
public static class DownloadHttpClient
{
    public static HttpClient Create(string appVersion = "1.0")
    {
#pragma warning disable CA2000 // El HttpClient se queda con el handler y lo libera él.
        var handler = new SocketsHttpHandler
        {
            AllowAutoRedirect = true,
            MaxAutomaticRedirections = 10,
            AutomaticDecompression = DecompressionMethods.None,
            PooledConnectionLifetime = TimeSpan.FromMinutes(10),
            ConnectTimeout = TimeSpan.FromSeconds(30),
        };
#pragma warning restore CA2000

        var client = new HttpClient(handler, disposeHandler: true)
        {
            Timeout = Timeout.InfiniteTimeSpan,
        };
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("Aifos", appVersion));
        return client;
    }
}
