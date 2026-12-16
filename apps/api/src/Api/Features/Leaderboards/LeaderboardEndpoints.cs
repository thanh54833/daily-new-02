using System.Globalization;
using System.Net;

namespace Api.Features.Leaderboards;

public static class LeaderboardEndpoints
{
    private const int CardEntryLimit = 10;

    public static IEndpointRouteBuilder MapLeaderboardEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/leaderboards");

        group.MapGet("/", async (IEnumerable<ILeaderboardSource> sources, SnapshotStore store, TimeProvider clock, CancellationToken ct) =>
        {
            var cards = new List<BoardCard>();
            foreach (var source in sources)
            {
                foreach (var board in source.Boards)
                {
                    cards.Add(await BuildCardAsync(source, board, store, clock, CardEntryLimit, ct));
                }
            }

            return Results.Ok(cards);
        }).WithName("ListLeaderboards");

        group.MapGet("/{sourceId}/{boardId}", async (string sourceId, string boardId, IEnumerable<ILeaderboardSource> sources, SnapshotStore store, TimeProvider clock, CancellationToken ct) =>
        {
            var key = $"{sourceId}/{boardId}";
            var source = sources.FirstOrDefault(s => s.Id == sourceId);
            var board = source?.Boards.FirstOrDefault(b => b.Key == key);
            if (source is null || board is null)
            {
                return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Không có bảng xếp hạng này", detail: key);
            }

            return Results.Ok(await BuildCardAsync(source, board, store, clock, int.MaxValue, ct));
        }).WithName("GetLeaderboard");

        group.MapPost("/{sourceId}/refresh", async (
            string sourceId,
            HttpContext http,
            IEnumerable<ILeaderboardSource> sources,
            IngestionRunner runner,
            SnapshotStore store,
            RefreshCooldown cooldown,
            TimeProvider clock,
            CancellationToken ct) =>
        {
            var ip = http.Connection.RemoteIpAddress;
            if (ip is null || !IPAddress.IsLoopback(ip))
            {
                return Results.Problem(statusCode: StatusCodes.Status403Forbidden, title: "Chỉ cho phép gọi từ localhost");
            }

            // Chặn trang web lạ trong trình duyệt gọi chéo (CORS "simple request" không cần preflight).
            if (http.Request.Headers.Origin.Count > 0
                && !(Uri.TryCreate(http.Request.Headers.Origin[0], UriKind.Absolute, out var origin) && origin.IsLoopback))
            {
                return Results.Problem(statusCode: StatusCodes.Status403Forbidden, title: "Origin không được phép");
            }

            var source = sources.FirstOrDefault(s => s.Id == sourceId);
            if (source is null)
            {
                return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Không có nguồn này", detail: sourceId);
            }

            if (!cooldown.TryAcquire(sourceId, out var retryAfter))
            {
                http.Response.Headers.RetryAfter = Math.Ceiling(retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);
                return Results.Problem(statusCode: StatusCodes.Status429TooManyRequests, title: "Refresh quá dày, thử lại sau");
            }

            await runner.RunAsync(source, ct);
            var cards = new List<BoardCard>();
            foreach (var board in source.Boards)
            {
                cards.Add(await BuildCardAsync(source, board, store, clock, CardEntryLimit, ct));
            }

            return Results.Ok(new RefreshResponse(cards));
        }).WithName("RefreshLeaderboardSource");

        return routes;
    }

    private static async Task<BoardCard> BuildCardAsync(
        ILeaderboardSource source, BoardInfo board, SnapshotStore store, TimeProvider clock, int limit, CancellationToken ct)
    {
        var ok = await store.LatestAsync(board.Key, SnapshotStatus.Ok, ct);
        var err = await store.LatestAsync(board.Key, SnapshotStatus.Error, ct);
        var state = BoardStatus.Compute(ok, err, source.Interval, clock.GetUtcNow());
        var entries = (ok?.Entries ?? [])
            .Take(limit)
            .Select(e => new EntryDto(e.Rank, e.Name, e.Value, e.Unit, e.Extra))
            .ToList();

        return new BoardCard(
            board.Key,
            source.Id,
            source.DisplayName,
            board.Title,
            state.ToString().ToLowerInvariant(),
            ok?.FetchedAt,
            state == BoardState.Error ? err?.Error : null,
            entries);
    }
}
