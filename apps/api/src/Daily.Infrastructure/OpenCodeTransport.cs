namespace Daily.Infrastructure;

public sealed class OpenCodeTransport
{
    public HttpMessageHandler Handler { get; set; } = new SocketsHttpHandler();
}
