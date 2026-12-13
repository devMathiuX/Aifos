using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Aifos.Core.Tests.Support;

/// <summary>
/// Servidor HTTP/1.1 mínimo sobre TcpListener (no necesita permisos de administrador en Windows,
/// a diferencia de HttpListener). Sirve un archivo con soporte de Range en /files/pack.bin
/// y redirige /redirect hacia otro host (127.0.0.1 vs localhost), como hace GitHub Releases.
/// </summary>
public sealed class LocalHttpServer : IAsyncDisposable
{
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    private readonly CancellationTokenSource _stop = new();
    private readonly Task _loop;
    private readonly byte[] _content;

    public LocalHttpServer(byte[] content)
    {
        _content = content;
        _listener.Start();
        Port = ((IPEndPoint)_listener.LocalEndpoint).Port;
        _loop = Task.Run(AcceptLoopAsync);
    }

    public int Port { get; }

    /// <summary>URL que redirige (302) a <see cref="FileUrl"/> en otro nombre de host.</summary>
    public string RedirectUrl => $"http://localhost:{Port}/redirect";

    public string FileUrl => $"http://127.0.0.1:{Port}/files/pack.bin";

    /// <summary>Header Range recibido en cada petición, con la ruta pedida ("ruta|range").</summary>
    public ConcurrentQueue<string> Log { get; } = new();

    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync();
        _listener.Stop();
        try
        {
            await _loop;
        }
        catch (Exception ex) when (ex is OperationCanceledException or SocketException or ObjectDisposedException)
        {
            // Esperado al cerrar.
        }

        _stop.Dispose();
    }

    private async Task AcceptLoopAsync()
    {
        while (!_stop.IsCancellationRequested)
        {
            var client = await _listener.AcceptTcpClientAsync(_stop.Token);
            _ = Task.Run(() => HandleAsync(client));
        }
    }

    private async Task HandleAsync(TcpClient client)
    {
        using (client)
        {
            var stream = client.GetStream();
            var (path, headers) = await ReadRequestAsync(stream);
            headers.TryGetValue("range", out var range);
            Log.Enqueue($"{path}|{range}");

            if (path == "/redirect")
            {
                await WriteAsync(stream, "302 Found", $"Location: {FileUrl}\r\nContent-Length: 0\r\n", []);
                return;
            }

            var from = ParseRangeStart(range);
            if (from is null)
            {
                await WriteAsync(stream, "200 OK", $"Content-Length: {_content.Length}\r\n", _content);
                return;
            }

            var body = _content[(int)from.Value..];
            var headersText = $"Content-Length: {body.Length}\r\nContent-Range: bytes {from}-{_content.Length - 1}/{_content.Length}\r\n";
            await WriteAsync(stream, "206 Partial Content", headersText, body);
        }
    }

    private static long? ParseRangeStart(string? range)
    {
        if (range is null || !range.StartsWith("bytes=", StringComparison.Ordinal))
        {
            return null;
        }

        return long.Parse(range[6..range.IndexOf('-', StringComparison.Ordinal)], System.Globalization.CultureInfo.InvariantCulture);
    }

    private static async Task<(string Path, Dictionary<string, string> Headers)> ReadRequestAsync(NetworkStream stream)
    {
        var buffer = new List<byte>();
        var one = new byte[1];
        while (!EndsWithBlankLine(buffer) && await stream.ReadAsync(one) == 1)
        {
            buffer.Add(one[0]);
        }

        var lines = Encoding.ASCII.GetString([.. buffer]).Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        var path = lines[0].Split(' ')[1];
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in lines.Skip(1))
        {
            var colon = line.IndexOf(':', StringComparison.Ordinal);
            headers[line[..colon].Trim().ToLowerInvariant()] = line[(colon + 1)..].Trim();
        }

        return (path, headers);
    }

    private static bool EndsWithBlankLine(List<byte> b) =>
        b.Count >= 4 && b[^4] == '\r' && b[^3] == '\n' && b[^2] == '\r' && b[^1] == '\n';

    private static async Task WriteAsync(NetworkStream stream, string status, string headers, byte[] body)
    {
        var head = Encoding.ASCII.GetBytes($"HTTP/1.1 {status}\r\n{headers}Connection: close\r\n\r\n");
        await stream.WriteAsync(head);
        await stream.WriteAsync(body);
    }
}
