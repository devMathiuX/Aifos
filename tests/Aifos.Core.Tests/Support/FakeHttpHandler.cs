using System.Net;
using System.Text;

namespace Aifos.Core.Tests.Support;

/// <summary>
/// HttpMessageHandler falso: responde lo que le diga el test, sin tocar la red.
/// </summary>
public sealed class FakeHttpHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
{
    public List<HttpRequestMessage> Requests { get; } = [];

    public static FakeHttpHandler Returning(HttpStatusCode status, string body = "")
    {
        return new FakeHttpHandler(_ => new HttpResponseMessage(status)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        });
    }

    public static FakeHttpHandler Throwing(Exception exception)
    {
        return new FakeHttpHandler(_ => throw exception);
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add(request);
        return Task.FromResult(respond(request));
    }
}
