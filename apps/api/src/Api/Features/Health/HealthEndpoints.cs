namespace Api.Features.Health;

public static class HealthEndpoints
{
    public sealed record PingResponse(string Status, DateTimeOffset Time);

    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("/ping", () => new PingResponse("ok", TimeProvider.System.GetUtcNow()))
            .WithName("Ping");
        return routes;
    }
}
