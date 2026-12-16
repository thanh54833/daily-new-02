using System.Net;
using System.Text.Json;
using Api.Features.ArtificialAnalysis;
using Api.Features.Leaderboards;
using Api.Tests.Arena;

namespace Api.Tests.ArtificialAnalysis;

public class ArtificialAnalysisSourceTests
{
    // Dựng theo OpenAPI chính thức (GET /api/v2/language/models/free): data[] + pagination.
    private static string Page(int page, bool hasMore, params (string Name, double? Index)[] models)
    {
        var data = models.Select((m, i) => new
        {
            id = $"id-{page}-{i}",
            name = m.Name,
            slug = $"slug-{page}-{i}",
            release_date = "2026-11-01",
            model_creator = new { id = "c1", name = "Creator " + (i % 2), color = "#cc785c" },
            evaluations = new { artificial_analysis_intelligence_index = m.Index },
        });
        return JsonSerializer.Serialize(new
        {
            tier = "free",
            intelligence_index_version = 5,
            pagination = new { page, page_size = models.Length, total_pages = 2, has_more = hasMore },
            data,
        });
    }

    private static HttpResponseMessage Ok(string body) => new(HttpStatusCode.OK) { Content = new StringContent(body) };

    private static readonly (string, double?)[] P1 = [("Model A", 59), ("Model B", 61.5), ("Model C", null), ("Model D", 40)];
    private static readonly (string, double?)[] P2 = [("Model E", 55), ("Model F", 30), ("Model G", 52.25)];

    [Fact]
    public void Parse_sorts_by_index_descending_and_skips_null_index()
    {
        var entries = ArtificialAnalysisSource.Parse([Page(1, true, P1), Page(2, false, P2)]);

        Assert.Equal(["Model B", "Model A", "Model E", "Model G", "Model D", "Model F"], entries.Select(e => e.Name));
        Assert.Equal([1, 2, 3, 4, 5, 6], entries.Select(e => e.Rank));
        Assert.Equal("score", entries[0].Unit);
        Assert.Equal(61.5, entries[0].Value);
        Assert.Equal("Creator 1", entries[0].Extra["creator"]);
    }

    [Fact]
    public void Parse_throws_when_data_missing() =>
        Assert.Throws<SourceParseException>(() => ArtificialAnalysisSource.Parse(["""{"tier":"free"}"""]));

    [Fact]
    public void Parse_throws_when_fewer_than_5_models_have_an_index() =>
        Assert.Throws<SourceParseException>(() => ArtificialAnalysisSource.Parse([Page(1, false, ("A", 1), ("B", null))]));

    [Fact]
    public async Task FetchAsync_follows_pagination_and_sends_api_key()
    {
        var handler = new FuncHandler(req =>
        {
            Assert.Equal("secret", req.Headers.GetValues("x-api-key").Single());
            return Ok(req.RequestUri!.Query.Contains("page=2", StringComparison.Ordinal) ? Page(2, false, P2) : Page(1, true, P1));
        });
        using var http = new HttpClient(handler);

        var boards = await new ArtificialAnalysisSource(http, "secret").FetchAsync(TestContext.Current.CancellationToken);

        Assert.Equal(2, handler.Requests.Count);
        Assert.All(handler.Requests, u => Assert.Equal("/api/v2/language/models/free", u.AbsolutePath));
        var board = Assert.Single(boards);
        Assert.Equal("artificialanalysis/intelligence", board.BoardKey);
        Assert.Equal(6, board.Entries.Count);
    }

    [Fact]
    public async Task FetchAsync_stops_after_max_pages_even_if_server_keeps_saying_has_more()
    {
        var handler = new FuncHandler(_ => Ok(Page(1, true, P1)));
        using var http = new HttpClient(handler);
        await new ArtificialAnalysisSource(http, "k").FetchAsync(TestContext.Current.CancellationToken);
        Assert.Equal(10, handler.Requests.Count);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, "key")]
    [InlineData(HttpStatusCode.TooManyRequests, "quota")]
    public async Task FetchAsync_explains_auth_and_rate_limit_errors(HttpStatusCode code, string word)
    {
        using var http = new HttpClient(new FuncHandler(_ => new HttpResponseMessage(code)));
        var ex = await Assert.ThrowsAsync<SourceParseException>(() => new ArtificialAnalysisSource(http, "k").FetchAsync(TestContext.Current.CancellationToken));
        Assert.Contains(word, ex.Message, StringComparison.OrdinalIgnoreCase);
    }
}
