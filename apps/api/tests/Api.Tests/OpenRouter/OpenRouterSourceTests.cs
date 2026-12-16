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
        Assert.Equal("DeepSeek V4.1 Flash 1214", first.Name);
        Assert.Equal("tokens", first.Unit);
        Assert.Equal(11e12, first.Value!.Value, 3);
        Assert.Equal("deepseek", first.Extra["author"]);
        Assert.Equal("+285%", first.Extra["change"]);
    }

    [Fact]
    public void Parse_throws_when_header_row_changes() =>
        Assert.Throws<SourceParseException>(() => OpenRouterSource.Parse(Fixture.Replace(">Rank<", ">#<", StringComparison.Ordinal)));

    [Fact]
    public void Parse_uses_the_today_table_not_the_unlabeled_weekly_one()
    {
        // Bảng đầu trang (84.6T, không nhãn) không phải "today"; chỉ bảng dưới tiêu đề "Top models today" được chấp nhận.
        var board = Assert.Single(OpenRouterSource.Parse(Fixture));
        Assert.DoesNotContain(board.Entries, e => e.Value is > 80e12 and < 90e12);
    }

    [Fact]
    public void Parse_throws_when_today_heading_is_missing_or_renamed() =>
        Assert.Throws<SourceParseException>(() => OpenRouterSource.Parse(Fixture.Replace("Top models today, as text", "Top models this week, as text", StringComparison.Ordinal)));

    [Fact]
    public void Parse_throws_when_token_column_header_changes() =>
        Assert.Throws<SourceParseException>(() => OpenRouterSource.Parse(Fixture.Replace(">Tokens<", ">Cost<", StringComparison.Ordinal)));

    [Fact]
    public void Parse_throws_when_fewer_than_10_rows()
    {
        var html = Fixture;
        var today = html.IndexOf("Top models today, as text", StringComparison.Ordinal);
        var start = html.IndexOf("<tr", html.IndexOf("</tr>", today, StringComparison.Ordinal) + 5, StringComparison.Ordinal);
        var end = html.IndexOf("</tr>", start, StringComparison.Ordinal) + 5;
        Assert.Throws<SourceParseException>(() => OpenRouterSource.Parse(html.Remove(start, end - start)));
    }

    [Fact]
    public void Parse_throws_when_no_token_value_is_readable()
    {
        var html = System.Text.RegularExpressions.Regex.Replace(Fixture, @"(?<=<td[^>]*>)\d+(\.\d+)?[KMBT](?= ?(tokens)?</td>)", "many");
        Assert.Throws<SourceParseException>(() => OpenRouterSource.Parse(html));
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
