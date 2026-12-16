using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Api.Features.Leaderboards;

namespace Api.Features.OpenRouter;

public sealed class OpenRouterSource(HttpClient http, TimeSpan? interval = null) : ILeaderboardSource
{
    private const string TopModelsKey = "openrouter/top-models";
    private const int MinRows = 10;
    private static readonly string[] ExpectedHeaders = ["Rank", "Model", "Author"];
    public static readonly Uri RankingsUri = new("https://openrouter.ai/rankings");

    public string Id => "openrouter";
    public string DisplayName => "OpenRouter";
    public TimeSpan Interval => interval ?? TimeSpan.FromHours(6);
    public IReadOnlyList<BoardInfo> Boards { get; } = [new(TopModelsKey, "Top models today")];

    public async Task<IReadOnlyList<BoardResult>> FetchAsync(CancellationToken ct)
    {
        using var res = await http.GetAsync(RankingsUri, ct);
        res.EnsureSuccessStatusCode();
        return Parse(await res.Content.ReadAsStringAsync(ct));
    }

    public static IReadOnlyList<BoardResult> Parse(string html)
    {
        using var doc = new HtmlParser().ParseDocument(html);
        var table = doc.QuerySelectorAll("table").FirstOrDefault(HasRankModelAuthor)
            ?? throw new SourceParseException("OpenRouter: không tìm thấy bảng Top models (Rank, Model, Author)");
        var tokenHeader = Headers(table)[3];
        if (!string.Equals(tokenHeader, "tokens processed", StringComparison.OrdinalIgnoreCase))
        {
            throw new SourceParseException($"OpenRouter: cột 4 là '{tokenHeader}', cần 'tokens processed'");
        }

        var rows = table.QuerySelectorAll("tbody tr, tr").Where(r => r.QuerySelector("td") is not null).Distinct().ToList();
        if (rows.Count < MinRows)
        {
            throw new SourceParseException($"OpenRouter: bảng chỉ có {rows.Count} dòng, cần ít nhất {MinRows}");
        }

        var entries = new List<BoardEntry>();
        foreach (var row in rows)
        {
            var cells = row.Children.ToList();
            if (cells.Count < 4 || !int.TryParse(cells[0].TextContent.Trim(), out var rank))
            {
                throw new SourceParseException("OpenRouter: dòng không đọc được rank");
            }

            var extra = new Dictionary<string, string> { ["author"] = cells[2].TextContent.Trim() };
            if (cells.Count > 4)
            {
                extra["change"] = cells[4].TextContent.Trim();
            }

            double? value = null;
            var raw = cells[3].TextContent.Trim();
            if (TokenCount.TryParse(raw, out var v))
            {
                value = v;
            }
            else
            {
                extra["raw"] = raw;
            }

            entries.Add(new BoardEntry(rank, cells[1].TextContent.Trim(), value, "tokens", extra));
        }

        return [new BoardResult(TopModelsKey, entries)];
    }

    private static List<string> Headers(IElement table) =>
        table.QuerySelectorAll("th[scope=col], thead th").Select(h => h.TextContent.Trim()).ToList();

    private static bool HasRankModelAuthor(IElement table)
    {
        var headers = Headers(table);
        return headers.Count >= 4 && ExpectedHeaders.Select((h, i) => headers[i] == h).All(ok => ok);
    }
}
