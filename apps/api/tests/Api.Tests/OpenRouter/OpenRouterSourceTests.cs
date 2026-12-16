using Api.Features.Leaderboards;
using Api.Features.OpenRouter;
using Api.Tests.OpenCode;

namespace Api.Tests.OpenRouter;

public class OpenRouterSourceTests
{
    private static string Fixture => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "openrouter-rankings.html"));

    [Fact]
    public void Parse_fixture_returns_top_models()
    {
        var board = Assert.Single(OpenRouterSource.Parse(Fixture));

        Assert.Equal("openrouter/top-models", board.BoardKey);
        Assert.Equal(10, board.Entries.Count);
        Assert.Equal(Enumerable.Range(1, 10), board.Entries.Select(e => e.Rank));
        var first = board.Entries[0];
        Assert.Equal("DeepSeek V4.1 Flash 1017", first.Name);
        Assert.Equal("tokens", first.Unit);
        Assert.Equal(84.6e12, first.Value!.Value, 3);
        Assert.Equal("deepseek", first.Extra["author"]);
        Assert.Equal("+17%", first.Extra["change"]);
    }

    [Fact]
    public void Parse_throws_when_header_row_changes() =>
        Assert.Throws<SourceParseException>(() => OpenRouterSource.Parse(Fixture.Replace(">Rank<", ">#<", StringComparison.Ordinal)));

    [Fact]
    public void Parse_throws_when_token_column_header_changes() =>
        Assert.Throws<SourceParseException>(() => OpenRouterSource.Parse(Fixture.Replace("tokens processed", "cost", StringComparison.Ordinal)));

    [Fact]
    public void Parse_throws_when_fewer_than_10_rows()
    {
        var html = Fixture;
        var start = html.IndexOf("<tr", html.IndexOf("</tr>", StringComparison.Ordinal) + 5, StringComparison.Ordinal);
        var end = html.IndexOf("</tr>", start, StringComparison.Ordinal) + 5;
        Assert.Throws<SourceParseException>(() => OpenRouterSource.Parse(html.Remove(start, end - start)));
    }

    [Fact]
    public void Parse_throws_when_no_table() =>
        Assert.Throws<SourceParseException>(() => OpenRouterSource.Parse("<html><body>Just a moment...</body></html>"));

    [Fact]
    public async Task FetchAsync_requests_rankings_page()
    {
        var handler = new StubHandler(Fixture);
        using var http = new HttpClient(handler);
        var boards = await new OpenRouterSource(http).FetchAsync(TestContext.Current.CancellationToken);
        Assert.Equal("https://openrouter.ai/rankings", handler.LastUri?.ToString());
        Assert.Single(boards);
    }
}
