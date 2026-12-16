using System.Net;

namespace Api.Tests;

public class HealthTests
{
    [Fact]
    public async Task Health_returns_ok()
    {
        using var factory = new ApiFactory();
        var res = await factory.CreateClient().GetAsync("/health", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }

    [Fact]
    public async Task Ping_returns_ok()
    {
        using var factory = new ApiFactory();
        var res = await factory.CreateClient().GetAsync("/api/ping", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }
}
