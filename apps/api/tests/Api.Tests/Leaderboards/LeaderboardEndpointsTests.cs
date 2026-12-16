using System.Net;
using System.Net.Http.Json;
using Api.Features.Leaderboards;

namespace Api.Tests.Leaderboards;

public class LeaderboardEndpointsTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static BoardEntry E(int r) => new(r, "m" + r, r * 100.0, "tokens", new Dictionary<string, string> { ["lab"] = "x" });

    private static async Task<BoardCard[]> List(HttpClient c) =>
        (await c.GetFromJsonAsync<BoardCard[]>("/api/leaderboards", Ct))!;

    [Fact]
    public async Task List_returns_empty_state_before_any_snapshot()
    {
        using var f = new ApiFactory();
        var cards = await List(f.CreateClient());

        var card = Assert.Single(cards);
        Assert.Equal("fake/main", card.Key);
        Assert.Equal("Main board", card.Title);
        Assert.Equal("Fake fake", card.SourceName);
        Assert.Equal("empty", card.State);
        Assert.Empty(card.Entries);
        Assert.Null(card.FetchedAt);
    }

    [Fact]
    public async Task List_returns_ok_card_with_max_10_entries()
    {
        using var f = new ApiFactory();
        await f.Store.SaveOkAsync("fake", "fake/main", f.Clock.GetUtcNow(), Enumerable.Range(1, 15).Select(E).ToList(), Ct);

        var card = Assert.Single(await List(f.CreateClient()));

        Assert.Equal("ok", card.State);
        Assert.Equal(10, card.Entries.Count);
        Assert.Equal(1, card.Entries[0].Rank);
        Assert.Equal("x", card.Entries[0].Extra["lab"]);
        Assert.Equal(f.Clock.GetUtcNow(), card.FetchedAt);
    }

    [Fact]
    public async Task Error_after_ok_keeps_old_entries_and_state_error()
    {
        using var f = new ApiFactory();
        await f.Store.SaveOkAsync("fake", "fake/main", f.Clock.GetUtcNow(), [E(1)], Ct);
        f.Clock.Advance(TimeSpan.FromMinutes(5));
        await f.Store.SaveErrorAsync("fake", "fake/main", f.Clock.GetUtcNow(), "parse broke", Ct);

        var card = Assert.Single(await List(f.CreateClient()));

        Assert.Equal("error", card.State);
        Assert.Equal("parse broke", card.Error);
        Assert.Single(card.Entries);
    }

    [Fact]
    public async Task Stale_when_older_than_two_intervals()
    {
        using var f = new ApiFactory(new FakeSource(intervalMinutes: 60));
        await f.Store.SaveOkAsync("fake", "fake/main", f.Clock.GetUtcNow(), [E(1)], Ct);
        f.Clock.Advance(TimeSpan.FromMinutes(121));

        var card = Assert.Single(await List(f.CreateClient()));

        Assert.Equal("stale", card.State);
        Assert.Single(card.Entries);
    }

    [Fact]
    public async Task Board_detail_returns_all_entries()
    {
        using var f = new ApiFactory();
        await f.Store.SaveOkAsync("fake", "fake/main", f.Clock.GetUtcNow(), Enumerable.Range(1, 15).Select(E).ToList(), Ct);

        var card = await f.CreateClient().GetFromJsonAsync<BoardCard>("/api/leaderboards/fake/main", Ct);

        Assert.Equal(15, card!.Entries.Count);
    }

    [Fact]
    public async Task Unknown_board_returns_404_problem_details()
    {
        using var f = new ApiFactory();
        var res = await f.CreateClient().GetAsync("/api/leaderboards/fake/nope", Ct);

        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
        Assert.Equal("application/problem+json", res.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Refresh_runs_source_and_returns_cards()
    {
        var src = new FakeSource();
        using var f = new ApiFactory(src);

        var res = await f.CreateClient().PostAsync("/api/leaderboards/fake/refresh", null, Ct);

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Equal(1, src.Calls);
        var body = await res.Content.ReadFromJsonAsync<RefreshResponse>(Ct);
        var card = Assert.Single(body!.Boards);
        Assert.Equal("ok", card.State);
    }

    [Fact]
    public async Task Refresh_twice_within_minute_returns_429_with_retry_after()
    {
        var src = new FakeSource();
        using var f = new ApiFactory(src);
        var c = f.CreateClient();
        await c.PostAsync("/api/leaderboards/fake/refresh", null, Ct);

        var res = await c.PostAsync("/api/leaderboards/fake/refresh", null, Ct);

        Assert.Equal(HttpStatusCode.TooManyRequests, res.StatusCode);
        Assert.NotNull(res.Headers.RetryAfter);
        Assert.Equal(1, src.Calls);

        f.Clock.Advance(TimeSpan.FromSeconds(61));
        Assert.Equal(HttpStatusCode.OK, (await c.PostAsync("/api/leaderboards/fake/refresh", null, Ct)).StatusCode);
    }

    [Fact]
    public async Task Refresh_unknown_source_returns_404()
    {
        using var f = new ApiFactory();
        var res = await f.CreateClient().PostAsync("/api/leaderboards/nope/refresh", null, Ct);
        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
    }

    [Fact]
    public async Task Refresh_from_non_loopback_returns_403()
    {
        var src = new FakeSource();
        using var f = new ApiFactory(src);
        var req = new HttpRequestMessage(HttpMethod.Post, "/api/leaderboards/fake/refresh");
        req.Headers.Add("X-Test-Remote-IP", "203.0.113.9");

        var res = await f.CreateClient().SendAsync(req, Ct);

        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
        Assert.Equal(0, src.Calls);
    }

    [Fact]
    public async Task Refresh_with_foreign_Origin_returns_403()
    {
        var src = new FakeSource();
        using var f = new ApiFactory(src);
        var req = new HttpRequestMessage(HttpMethod.Post, "/api/leaderboards/fake/refresh");
        req.Headers.Add("Origin", "https://evil.example");

        var res = await f.CreateClient().SendAsync(req, Ct);

        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
        Assert.Equal(0, src.Calls);
    }

    [Fact]
    public async Task Refresh_with_localhost_Origin_is_allowed()
    {
        using var f = new ApiFactory();
        var req = new HttpRequestMessage(HttpMethod.Post, "/api/leaderboards/fake/refresh");
        req.Headers.Add("Origin", "http://localhost:5173");

        Assert.Equal(HttpStatusCode.OK, (await f.CreateClient().SendAsync(req, Ct)).StatusCode);
    }
}
