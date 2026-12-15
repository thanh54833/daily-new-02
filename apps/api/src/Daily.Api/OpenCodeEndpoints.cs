using System.Globalization;
using Daily.Application;

namespace Daily.Api;

public static class Problems
{
    public const string BadRequest = "https://daily.local/problems/bad-request";
    public const string Conflict = "https://daily.local/problems/conflict";
    public const string InvalidDocument = "https://daily.local/problems/invalid-document";
    public const string Upstream = "https://daily.local/problems/upstream";
    public const string Storage = "https://daily.local/problems/storage";
    public const string NotFound = "https://daily.local/problems/not-found";

    public static IResult Of(HttpContext http, int status, string title, string type, string detail)
    {
        var requestId = http.Items["requestId"] as string ?? "";
        return Results.Problem(
            detail: detail,
            statusCode: status,
            title: title,
            type: type,
            extensions: new Dictionary<string, object?> { ["requestId"] = requestId });
    }
}

public static class OpenCodeEndpoints
{
    public static IEndpointRouteBuilder MapOpenCodeEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/sources/opencode");
        group.AddEndpointFilter(async (context, next) =>
        {
            try
            {
                return await next(context);
            }
            catch (CollectBusyException exception)
            {
                return Problems.Of(context.HttpContext, StatusCodes.Status409Conflict, "Đang thu thập", Problems.Conflict, exception.Message);
            }
            catch (DocumentInvalidException exception)
            {
                return Problems.Of(context.HttpContext, StatusCodes.Status422UnprocessableEntity, "Dữ liệu không hợp lệ", Problems.InvalidDocument, exception.Message);
            }
            catch (OpenCodeUpstreamException exception)
            {
                return Problems.Of(context.HttpContext, StatusCodes.Status502BadGateway, "Không tải được OpenCode", Problems.Upstream, exception.Message);
            }
            catch (SnapshotNotFoundException exception)
            {
                return Problems.Of(context.HttpContext, StatusCodes.Status404NotFound, "Không có snapshot", Problems.NotFound, exception.Message);
            }
            catch (Exception)
            {
                return Problems.Of(context.HttpContext, StatusCodes.Status500InternalServerError, "Lỗi lưu trữ", Problems.Storage, "Không ghi hoặc đọc được snapshot.");
            }
        });

        group.MapPost("/collect", async (CollectOpenCode collect, CancellationToken cancellationToken) =>
        {
            var result = await collect.ExecuteAsync(cancellationToken);
            return Results.Json(result, statusCode: StatusCodes.Status201Created);
        });

        group.MapGet("/snapshots/latest", (SnapshotQueries queries) =>
            Results.Ok(new LatestSnapshot(queries.Latest())));

        group.MapGet("/snapshots", (string? limit, SnapshotQueries queries, HttpContext http) =>
        {
            var parsed = 20;
            if (limit is not null
                && (!int.TryParse(limit, NumberStyles.None, CultureInfo.InvariantCulture, out parsed) || parsed < 1 || parsed > 100))
            {
                return Problems.Of(http, StatusCodes.Status400BadRequest, "Tham số không hợp lệ", Problems.BadRequest, "limit phải là số nguyên từ 1 đến 100.");
            }

            return Results.Ok(queries.List(parsed));
        });

        group.MapGet("/snapshots/{id}", (string id, SnapshotQueries queries, HttpContext http) =>
        {
            if (!long.TryParse(id, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed) || parsed < 1)
            {
                return Problems.Of(http, StatusCodes.Status400BadRequest, "Tham số không hợp lệ", Problems.BadRequest, "id không hợp lệ.");
            }

            return Results.Ok(queries.GetRequired(parsed));
        });

        return app;
    }
}
