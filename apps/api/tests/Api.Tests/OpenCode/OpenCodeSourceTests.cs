using System.Net;
using Api.Features.Leaderboards;
using Api.Features.OpenCode;

namespace Api.Tests.OpenCode;

public class OpenCodeSourceTests
{
    private static string Fixture => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "opencode-index.json"));

    [Fact]
    public void Parse_fixture_returns_two_boards_with_ranked_entries()
    {
        var boards = OpenCodeSource.Parse(Fixture);

        var week = Assert.Single(boards, b => b.BoardKey == "opencode/top-models-week");
        var day = Assert.Single(boards, b => b.BoardKey == "opencode/top-models-day");
        Assert.Equal(2, boards.Count);
        Assert.Equal(1, week.Entries[0].Rank);
        Assert.Equal("tokens", week.Entries[0].Unit);
        Assert.True(week.Entries[0].Value > 0);
        Assert.True(week.Entries[0].Extra.ContainsKey("lab"));
        Assert.True(week.Entries[0].Extra.ContainsKey("changePercent"));
        Assert.False(day.Entries[0].Extra.ContainsKey("changePercent"));
    }

    [Fact]
    public void Parse_throws_SourceParseException_when_leaderboard_missing() =>
        Assert.Throws<SourceParseException>(() => OpenCodeSource.Parse("""{"page":"x"}"""));

    [Fact]
    public void Parse_throws_SourceParseException_on_invalid_json() =>
        Assert.Throws<SourceParseException>(() => OpenCodeSource.Parse("<html>blocked</html>"));

    [Fact]
    public void Parse_throws_when_no_token_value_is_readable() =>
        Assert.Throws<SourceParseException>(() => OpenCodeSource.Parse(
            """{"leaderboard":{"pastWeek":[{"rank":1,"name":"M","tokens":"n/a"},{"rank":2,"name":"N","tokens":"?"}],"pastDay":[{"rank":1,"name":"M","tokens":5}]}}"""));

    [Fact]
    public void Unreadable_tokens_gives_null_value_and_keeps_raw()
    {
        const string json = """{"leaderboard":{"pastWeek":[{"rank":1,"name":"M","lab":"l","tokens":"n/a"},{"rank":2,"name":"N","lab":"l","tokens":9}],"pastDay":[{"rank":1,"name":"M","lab":"l","tokens":5}]}}""";
        var week = OpenCodeSource.Parse(json).Single(b => b.BoardKey.EndsWith("week", StringComparison.Ordinal));
        Assert.Null(week.Entries[0].Value);
        Assert.Equal("n/a", week.Entries[0].Extra["raw"]);
    }

    [Fact]
    public async Task FetchAsync_requests_index_json()
    {
        var handler = new StubHandler(Fixture);
        using var http = new HttpClient(handler);
        var boards = await new OpenCodeSource(http).FetchAsync(TestContext.Current.CancellationToken);
        Assert.Equal("https://opencode.ai/data/index.json", handler.LastUri?.ToString());
        Assert.Equal(2, boards.Count);
    }

    [Fact]
    public async Task FetchAsync_throws_on_http_error()
    {
        using var http = new HttpClient(new StubHandler("nope", HttpStatusCode.Forbidden));
        await Assert.ThrowsAsync<HttpRequestException>(() => new OpenCodeSource(http).FetchAsync(TestContext.Current.CancellationToken));
    }
}

public sealed class StubHandler(string body, HttpStatusCode status = HttpStatusCode.OK) : HttpMessageHandler
{
    public Uri? LastUri { get; private set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        LastUri = request.RequestUri;
        return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body) });
    }
}
