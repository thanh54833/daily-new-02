using System.Net;
using System.Text.Json;
using Api.Features.Arena;
using Api.Features.Leaderboards;

namespace Api.Tests.Arena;

public sealed class FuncHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
{
    public List<Uri> Requests { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add(request.RequestUri!);
        return Task.FromResult(respond(request));
    }
}

public class ArenaSourceTests
{
    private static string Fx(string name) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", name));

    [Fact]
    public void Parse_text_fixture_returns_ranked_elo_entries()
    {
        var entries = ArenaSource.ParseRows(Fx("arena-text.json"), "text");

        Assert.Equal(20, entries.Count);
        var first = entries[0];
        Assert.Equal(1, first.Rank);
        Assert.Equal("GPT-6.3 Astra (Max)", first.Name);
        Assert.Equal("elo", first.Unit);
        Assert.InRange(first.Value!.Value, 1545, 1547);
        Assert.Equal("openai", first.Extra["organization"]);
        Assert.Equal("Proprietary", first.Extra["license"]);
        Assert.True(first.Extra.ContainsKey("votes"));
        Assert.True(first.Extra.ContainsKey("ci"));
        Assert.Equal(entries.Select(e => e.Rank).Order(), entries.Select(e => e.Rank));
    }

    [Fact]
    public void Parse_sorts_by_rank_when_rows_arrive_shuffled()
    {
        using var doc = JsonDocument.Parse(Fx("arena-text.json"));
        var rows = doc.RootElement.GetProperty("rows").EnumerateArray().Reverse().Select(r => r.GetRawText());
        var json = $$"""{"rows":[{{string.Join(",", rows)}}]}""";
        Assert.Equal(1, ArenaSource.ParseRows(json, "text")[0].Rank);
    }

    [Fact]
    public void Parse_throws_when_rows_missing() =>
        Assert.Throws<SourceParseException>(() => ArenaSource.ParseRows("""{"error":"x"}""", "text"));

    [Fact]
    public void Parse_throws_when_too_few_rows() =>
        Assert.Throws<SourceParseException>(() => ArenaSource.ParseRows("""{"rows":[{"row":{"model_name":"a","rating":1,"rank":1}}]}""", "text"));

    [Fact]
    public void Parse_throws_when_rating_field_missing()
    {
        var rows = string.Join(",", Enumerable.Range(1, 6).Select(i => $$$"""{"row":{"model_name":"m{{{i}}}","rank":{{{i}}}}}"""));
        Assert.Throws<SourceParseException>(() => ArenaSource.ParseRows($$"""{"rows":[{{rows}}]}""", "text"));
    }

    [Fact]
    public async Task FetchAsync_requests_text_and_webdev_overall_from_datasets_server()
    {
        var handler = new FuncHandler(req => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(Fx(req.RequestUri!.Query.Contains("config=webdev", StringComparison.Ordinal) ? "arena-webdev.json" : "arena-text.json")),
        });
        using var http = new HttpClient(handler);

        var boards = await new ArenaSource(http).FetchAsync(TestContext.Current.CancellationToken);

        Assert.Equal(["arena/text-overall", "arena/webdev-overall"], boards.Select(b => b.BoardKey));
        Assert.All(handler.Requests, u => Assert.Equal("datasets-server.huggingface.co", u.Host));
        Assert.All(handler.Requests, u => Assert.Contains("split=latest", u.Query, StringComparison.Ordinal));
        Assert.All(handler.Requests, u => Assert.Contains("overall", Uri.UnescapeDataString(u.Query), StringComparison.Ordinal));
    }

    [Fact]
    public async Task FetchAsync_retries_once_on_server_error()
    {
        var calls = 0;
        var handler = new FuncHandler(_ => ++calls == 1
            ? new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
            : new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(Fx("arena-text.json")) });
        using var http = new HttpClient(handler);
        var source = new ArenaSource(http) { RetryDelay = TimeSpan.Zero };

        var boards = await source.FetchAsync(TestContext.Current.CancellationToken);

        Assert.Equal(2, boards.Count);
        Assert.Equal(3, calls); // text: 503 rồi 200; webdev: 200
    }

    [Fact]
    public async Task FetchAsync_throws_when_server_keeps_failing()
    {
        using var http = new HttpClient(new FuncHandler(_ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)));
        var source = new ArenaSource(http) { RetryDelay = TimeSpan.Zero };
        await Assert.ThrowsAsync<HttpRequestException>(() => source.FetchAsync(TestContext.Current.CancellationToken));
    }
}
