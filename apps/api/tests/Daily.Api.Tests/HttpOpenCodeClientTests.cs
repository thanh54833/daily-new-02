using System.Net;
using Daily.Application;
using Daily.Infrastructure;

namespace Daily.Api.Tests;

public sealed class HttpOpenCodeClientTests
{
    [Fact]
    public async Task GetRawAsync_returns_body_on_success()
    {
        var handler = new StubHandler
        {
            Respond = (_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{\"ok\":true}"),
            }),
        };
        var client = Client(handler, TimeSpan.FromSeconds(2));
        Assert.Equal("{\"ok\":true}", await client.GetRawAsync(CancellationToken.None));
    }

    [Fact]
    public async Task GetRawAsync_maps_http_error_network_and_timeout()
    {
        var httpError = Client(new StubHandler
        {
            Respond = (_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError)),
        }, TimeSpan.FromSeconds(2));
        var error = await Assert.ThrowsAsync<OpenCodeUpstreamException>(() => httpError.GetRawAsync(CancellationToken.None));
        Assert.Contains("500", error.Message, StringComparison.Ordinal);

        var network = Client(new StubHandler
        {
            Respond = (_, _) => Task.FromException<HttpResponseMessage>(new HttpRequestException("down")),
        }, TimeSpan.FromSeconds(2));
        var networkError = await Assert.ThrowsAsync<OpenCodeUpstreamException>(() => network.GetRawAsync(CancellationToken.None));
        Assert.Equal("Không tải được dữ liệu OpenCode.", networkError.Message);

        var timeout = Client(new StubHandler
        {
            Respond = async (_, token) =>
            {
                await Task.Delay(Timeout.Infinite, token);
                return new HttpResponseMessage(HttpStatusCode.OK);
            },
        }, TimeSpan.FromMilliseconds(50));
        var timeoutError = await Assert.ThrowsAsync<OpenCodeUpstreamException>(() => timeout.GetRawAsync(CancellationToken.None));
        Assert.Equal("Không tải được dữ liệu OpenCode.", timeoutError.Message);
    }

    private static HttpOpenCodeClient Client(StubHandler handler, TimeSpan timeout) =>
        new(new OpenCodeTransport { Handler = handler }, "http://example.test/index.json", timeout);
}

public sealed class StubHandler : HttpMessageHandler
{
    public Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> Respond { get; set; } =
        (_, _) => throw new InvalidOperationException("Chưa gán phản hồi giả.");

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
        Respond(request, cancellationToken);
}
