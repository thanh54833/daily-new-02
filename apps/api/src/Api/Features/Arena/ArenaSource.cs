using System.Globalization;
using System.Text.Json;
using Api.Features.Leaderboards;

namespace Api.Features.Arena;

/// <summary>LMArena qua dataset công khai trên Hugging Face (CC-BY-4.0); arena.ai chặn bot bằng Cloudflare.</summary>
public sealed class ArenaSource(HttpClient http, TimeSpan? interval = null) : ILeaderboardSource
{
    private const int MaxEntries = 20;
    private const int MinRows = 5;
    private const string Dataset = "lmarena-ai/leaderboard-dataset";

    private static readonly (string Config, string Key, string Title)[] BoardDefs =
    [
        ("text", "arena/text-overall", "Text Arena, overall"),
        ("webdev", "arena/webdev-overall", "WebDev Arena, overall"),
    ];

    public string Id => "arena";
    public string DisplayName => "LMArena";
    public TimeSpan Interval => interval ?? TimeSpan.FromHours(6);
    public TimeSpan RetryDelay { get; init; } = TimeSpan.FromSeconds(1);
    public IReadOnlyList<BoardInfo> Boards { get; } = BoardDefs.Select(d => new BoardInfo(d.Key, d.Title)).ToList();

    public async Task<IReadOnlyList<BoardResult>> FetchAsync(CancellationToken ct)
    {
        var results = new List<BoardResult>();
        foreach (var (config, key, _) in BoardDefs)
        {
            var json = await GetWithRetryAsync(RowsUri(config), ct);
            results.Add(new BoardResult(key, ParseRows(json, config)));
        }

        return results;
    }

    public static IReadOnlyList<BoardEntry> ParseRows(string json, string config)
    {
        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(json);
        }
        catch (JsonException ex)
        {
            throw new SourceParseException($"Arena ({config}): không phải JSON hợp lệ", ex);
        }

        using (doc)
        {
            if (!doc.RootElement.TryGetProperty("rows", out var rows) || rows.ValueKind != JsonValueKind.Array)
            {
                throw new SourceParseException($"Arena ({config}): thiếu mục rows");
            }

            var parsed = new List<BoardEntry>();
            foreach (var item in rows.EnumerateArray())
            {
                parsed.Add(ParseRow(item, config));
            }

            if (parsed.Count < MinRows)
            {
                throw new SourceParseException($"Arena ({config}): chỉ có {parsed.Count} dòng, cần ít nhất {MinRows}");
            }

            return parsed.OrderBy(e => e.Rank).Take(MaxEntries).ToList();
        }
    }

    private static BoardEntry ParseRow(JsonElement item, string config)
    {
        if (!item.TryGetProperty("row", out var r)
            || !r.TryGetProperty("model_name", out var name) || name.ValueKind != JsonValueKind.String
            || !r.TryGetProperty("rank", out var rank) || rank.ValueKind != JsonValueKind.Number
            || !r.TryGetProperty("rating", out var rating) || rating.ValueKind != JsonValueKind.Number)
        {
            throw new SourceParseException($"Arena ({config}): dòng thiếu model_name/rank/rating");
        }

        var extra = new Dictionary<string, string>();
        if (r.TryGetProperty("organization", out var org) && org.ValueKind == JsonValueKind.String)
        {
            extra["organization"] = org.GetString()!;
        }

        if (r.TryGetProperty("license", out var lic) && lic.ValueKind == JsonValueKind.String)
        {
            extra["license"] = lic.GetString()!;
        }

        if (r.TryGetProperty("vote_count", out var votes) && votes.ValueKind == JsonValueKind.Number)
        {
            extra["votes"] = votes.GetDouble().ToString("0", CultureInfo.InvariantCulture);
        }

        if (r.TryGetProperty("rating_lower", out var lo) && lo.ValueKind == JsonValueKind.Number
            && r.TryGetProperty("rating_upper", out var hi) && hi.ValueKind == JsonValueKind.Number)
        {
            extra["ci"] = "±" + ((hi.GetDouble() - lo.GetDouble()) / 2).ToString("0", CultureInfo.InvariantCulture);
        }

        return new BoardEntry((int)Math.Round(rank.GetDouble()), name.GetString()!, rating.GetDouble(), "elo", extra);
    }

    private static Uri RowsUri(string config)
    {
        var where = Uri.EscapeDataString("\"category\"='overall'");
        return new Uri($"https://datasets-server.huggingface.co/filter?dataset={Uri.EscapeDataString(Dataset)}&config={config}&split=latest&where={where}&offset=0&length=100");
    }

    private async Task<string> GetWithRetryAsync(Uri uri, CancellationToken ct)
    {
        for (var attempt = 0; ; attempt++)
        {
            using var res = await http.GetAsync(uri, ct);
            if (res.IsSuccessStatusCode)
            {
                return await res.Content.ReadAsStringAsync(ct);
            }

            if (attempt >= 1 || (int)res.StatusCode < 500)
            {
                res.EnsureSuccessStatusCode();
            }

            await Task.Delay(RetryDelay, ct);
        }
    }
}
