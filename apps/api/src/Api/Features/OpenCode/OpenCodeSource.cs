using System.Globalization;
using System.Text.Json;
using Api.Features.Leaderboards;

namespace Api.Features.OpenCode;

public sealed class OpenCodeSource(HttpClient http, TimeSpan? interval = null) : ILeaderboardSource
{
    private const string WeekKey = "opencode/top-models-week";
    private const string DayKey = "opencode/top-models-day";
    public static readonly Uri IndexUri = new("https://opencode.ai/data/index.json");

    public string Id => "opencode";
    public string DisplayName => "OpenCode Data";
    public TimeSpan Interval => interval ?? TimeSpan.FromHours(3);

    public IReadOnlyList<BoardInfo> Boards { get; } =
    [
        new(WeekKey, "Top models by tokens, past 7 days"),
        new(DayKey, "Top models by tokens, past day"),
    ];

    public async Task<IReadOnlyList<BoardResult>> FetchAsync(CancellationToken ct)
    {
        using var res = await http.GetAsync(IndexUri, ct);
        res.EnsureSuccessStatusCode();
        return Parse(await res.Content.ReadAsStringAsync(ct));
    }

    public static IReadOnlyList<BoardResult> Parse(string json)
    {
        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(json);
        }
        catch (JsonException ex)
        {
            throw new SourceParseException("OpenCode không trả JSON hợp lệ", ex);
        }

        using (doc)
        {
            if (!doc.RootElement.TryGetProperty("leaderboard", out var lb))
            {
                throw new SourceParseException("OpenCode: thiếu mục leaderboard");
            }

            return [ParseBoard(lb, "pastWeek", WeekKey), ParseBoard(lb, "pastDay", DayKey)];
        }
    }

    private static BoardResult ParseBoard(JsonElement lb, string prop, string key)
    {
        if (!lb.TryGetProperty(prop, out var arr) || arr.ValueKind != JsonValueKind.Array)
        {
            throw new SourceParseException($"OpenCode: thiếu leaderboard.{prop}");
        }

        var entries = new List<BoardEntry>();
        foreach (var item in arr.EnumerateArray())
        {
            if (!item.TryGetProperty("rank", out var rank) || !rank.TryGetInt32(out var r)
                || !item.TryGetProperty("name", out var name) || name.ValueKind != JsonValueKind.String)
            {
                throw new SourceParseException($"OpenCode: dòng thiếu rank/name trong {prop}");
            }

            var extra = new Dictionary<string, string>();
            if (item.TryGetProperty("lab", out var lab) && lab.ValueKind == JsonValueKind.String)
            {
                extra["lab"] = lab.GetString()!;
            }

            if (item.TryGetProperty("changePercent", out var ch) && ch.ValueKind == JsonValueKind.Number)
            {
                extra["changePercent"] = ch.GetDouble().ToString(CultureInfo.InvariantCulture);
            }

            var value = ReadTokens(item, extra);
            entries.Add(new BoardEntry(r, name.GetString()!, value, "tokens", extra));
        }

        if (entries.Count > 0 && entries.All(e => e.Value is null))
        {
            throw new SourceParseException($"OpenCode: không đọc được giá trị tokens nào trong {prop} (định dạng có thể đã đổi)");
        }

        return new BoardResult(key, entries);
    }

    private static double? ReadTokens(JsonElement item, Dictionary<string, string> extra)
    {
        if (!item.TryGetProperty("tokens", out var t))
        {
            return null;
        }

        if (t.ValueKind == JsonValueKind.Number)
        {
            return t.GetDouble();
        }

        var raw = t.ToString();
        if (double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var d))
        {
            return d;
        }

        extra["raw"] = raw;
        return null;
    }
}
