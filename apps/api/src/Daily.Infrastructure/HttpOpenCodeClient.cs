using Daily.Application;

namespace Daily.Infrastructure;

public sealed class HttpOpenCodeClient(OpenCodeTransport transport, string url, TimeSpan timeout) : IOpenCodeClient
{
    public async Task<string> GetRawAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var invoker = new HttpMessageInvoker(transport.Handler, disposeHandler: false);
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutSource.CancelAfter(timeout);
            using var response = await invoker.SendAsync(request, timeoutSource.Token).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                throw new OpenCodeUpstreamException($"OpenCode trả {(int)response.StatusCode}.");
            }

            return await response.Content.ReadAsStringAsync(timeoutSource.Token).ConfigureAwait(false);
        }
        catch (OpenCodeUpstreamException)
        {
            throw;
        }
        catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException)
        {
            throw new OpenCodeUpstreamException("Không tải được dữ liệu OpenCode.", exception);
        }
    }
}
