using System.Net;
using System.Net.Http.Headers;

namespace Aifos.Core.Tests.Support;

/// <summary>
/// Servidor de archivos falso (HttpMessageHandler). Por defecto respeta Range como GitHub,
/// pero cada test puede cambiar la respuesta de una petición puntual con <see cref="Override"/>.
/// </summary>
public sealed class FakeFileServer(byte[] content) : HttpMessageHandler
{
    public byte[] Content { get; set; } = content;

    /// <summary>Contenido por ruta de URL (por ejemplo "/v1/pack.7z.001"); si no está, se usa <see cref="Content"/>.</summary>
    public Dictionary<string, byte[]> ContentByPath { get; } = new(StringComparer.Ordinal);

    /// <summary>Rangos pedidos en cada petición (null = sin Range).</summary>
    public List<long?> RequestedRanges { get; } = [];

    /// <summary>
    /// Respuesta especial para la petición número N (0 = la primera).
    /// Si devuelve null se usa el comportamiento normal.
    /// </summary>
    public Func<int, HttpRequestMessage, HttpResponseMessage?>? Override { get; set; }

    public int RequestCount => RequestedRanges.Count;

    public static HttpResponseMessage Status(HttpStatusCode code) => new(code) { Content = new ByteArrayContent([]) };

    /// <summary>Respuesta 200 con el contenido completo.</summary>
    public static HttpResponseMessage Full(byte[] data) => new(HttpStatusCode.OK) { Content = new ByteArrayContent(data) };

    /// <summary>Respuesta 206 desde <paramref name="from"/>.</summary>
    public static HttpResponseMessage Partial(byte[] data, long from)
    {
        var body = new ByteArrayContent(data[(int)from..]);
        body.Headers.ContentRange = new ContentRangeHeaderValue(from, data.Length - 1, data.Length);
        return new HttpResponseMessage(HttpStatusCode.PartialContent) { Content = body };
    }

    /// <summary>Respuesta que manda <paramref name="cutAfter"/> bytes y después "se corta la red".</summary>
    public static HttpResponseMessage CutAfter(HttpResponseMessage response, int cutAfter)
    {
        ArgumentNullException.ThrowIfNull(response);
        var original = response.Content;
        var bytes = original.ReadAsByteArrayAsync().GetAwaiter().GetResult();
        var cut = new StreamContent(new FailingStream(bytes, cutAfter));
        foreach (var header in original.Headers)
        {
            cut.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }

        cut.Headers.ContentLength = null;
        response.Content = cut;
        original.Dispose();
        return response;
    }

    /// <summary>Respuesta 200 cuyo cuerpo nunca manda datos (servidor colgado).</summary>
    public static HttpResponseMessage Hanging() => new(HttpStatusCode.OK) { Content = new StreamContent(new HangingStream()) };

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var index = RequestedRanges.Count;
        var from = request.Headers.Range?.Ranges.First().From;
        RequestedRanges.Add(from);

        var data = ContentByPath.TryGetValue(request.RequestUri!.AbsolutePath, out var routed) ? routed : Content;
        var response = Override?.Invoke(index, request) ?? DefaultResponse(data, from);
        response.RequestMessage = request;
        return Task.FromResult(response);
    }

    private static HttpResponseMessage DefaultResponse(byte[] data, long? from)
    {
        if (from is null or 0)
        {
            return Full(data);
        }

        if (from >= data.Length)
        {
            var response = Status(HttpStatusCode.RequestedRangeNotSatisfiable);
            response.Content.Headers.ContentRange = new ContentRangeHeaderValue(data.Length);
            return response;
        }

        return Partial(data, from.Value);
    }

    private sealed class FailingStream(byte[] data, int cutAfter) : MemoryStream(data)
    {
        public override int Read(byte[] buffer, int offset, int count)
        {
            var remaining = cutAfter - (int)Position;
            if (remaining <= 0)
            {
                throw new IOException("Conexión cortada (simulada).");
            }

            return base.Read(buffer, offset, Math.Min(count, remaining));
        }

        public override int Read(Span<byte> buffer)
        {
            var temp = new byte[buffer.Length];
            var read = Read(temp, 0, temp.Length);
            temp.AsSpan(0, read).CopyTo(buffer);
            return read;
        }

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return ValueTask.FromResult(Read(buffer.Span));
        }

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            return ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();
        }
    }

    private sealed class HangingStream : Stream
    {
        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => throw new NotSupportedException();

        public override long Position { get => 0; set => throw new NotSupportedException(); }

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            return 0;
        }

        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        public override void Flush()
        {
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
