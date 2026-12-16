using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Api.Features.Leaderboards;

namespace Api.Features.OpenRouter;

public sealed class OpenRouterSource(HttpClient http, TimeSpan? interval = null) : ILeaderboardSource
{
    private const string TopModelsKey = "openrouter/top-models";
    private const int MinRows = 10;
    private const string TodayHeading = "Top models today, as text";
    private static readonly string[] ExpectedHeaders = ["Rank", "Model", "Author", "Tokens"];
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
        // Bảng đầu trang không có nhãn (là tab tuần); bảng "today" chỉ nhận diện được qua tiêu đề của phần văn bản đi kèm.
        var heading = doc.QuerySelectorAll("h3").FirstOrDefault(h => h.TextContent.Trim() == TodayHeading)
            ?? throw new SourceParseException($"OpenRouter: không thấy mục '{TodayHeading}'");
        var table = heading.ParentElement?.QuerySelector("table")
            ?? throw new SourceParseException("OpenRouter: mục today không có bảng");
        var headers = Headers(table);
        if (!headers.Take(ExpectedHeaders.Length).SequenceEqual(ExpectedHeaders))
        {
            throw new SourceParseException($"OpenRouter: tiêu đề cột là [{string.Join(", ", headers)}], cần [{string.Join(", ", ExpectedHeaders)}, ...]");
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

        if (entries.All(e => e.Value is null))
        {
            throw new SourceParseException("OpenRouter: không đọc được giá trị tokens nào (định dạng có thể đã đổi)");
        }

        return [new BoardResult(TopModelsKey, entries)];
    }

    private static List<string> Headers(IElement table) =>
        table.QuerySelectorAll("th[scope=col], thead th").Select(h => h.TextContent.Trim()).ToList();
}
