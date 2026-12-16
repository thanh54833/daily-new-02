using System.Net;
using System.Text.Json;
using Api.Features.Leaderboards;

namespace Api.Features.ArtificialAnalysis;

/// <summary>
/// API miễn phí của Artificial Analysis (cần key trong header x-api-key; bắt buộc ghi nguồn; chỉ dùng nội bộ).
/// Cấu trúc theo OpenAPI công bố: GET /api/v2/language/models/free?page=N.
/// </summary>
public sealed class ArtificialAnalysisSource(HttpClient http, string apiKey, TimeSpan? interval = null) : ILeaderboardSource
{
    private const string BoardKey = "artificialanalysis/intelligence";
    private const int MaxPages = 10;
    private const int MaxEntries = 20;
    private const int MinScored = 5;

    public string Id => "artificialanalysis";
    public string DisplayName => "Artificial Analysis";
    public TimeSpan Interval => interval ?? TimeSpan.FromHours(6);
    public IReadOnlyList<BoardInfo> Boards { get; } = [new(BoardKey, "Intelligence Index")];

    public async Task<IReadOnlyList<BoardResult>> FetchAsync(CancellationToken ct)
    {
        var pages = new List<string>();
        for (var page = 1; page <= MaxPages; page++)
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, new Uri($"https://artificialanalysis.ai/api/v2/language/models/free?page={page}"));
            req.Headers.Add("x-api-key", apiKey);
            using var res = await http.SendAsync(req, ct);
            if (res.StatusCode == HttpStatusCode.Unauthorized)
            {
                throw new SourceParseException("Artificial Analysis: API key không hợp lệ hoặc thiếu (Leaderboard:ArtificialAnalysis:ApiKey)");
            }

            if (res.StatusCode == HttpStatusCode.TooManyRequests)
            {
                throw new SourceParseException("Artificial Analysis: hết quota API, thử lại sau");
            }

            res.EnsureSuccessStatusCode();
            var body = await res.Content.ReadAsStringAsync(ct);
            pages.Add(body);
            if (!HasMore(body))
            {
                break;
            }
        }

        return [new BoardResult(BoardKey, Parse(pages))];
    }

    public static IReadOnlyList<BoardEntry> Parse(IReadOnlyList<string> pages)
    {
        var scored = new List<(string Name, double Index, string? Creator)>();
        foreach (var body in pages)
        {
            JsonDocument doc;
            try
            {
                doc = JsonDocument.Parse(body);
            }
            catch (JsonException ex)
            {
                throw new SourceParseException("Artificial Analysis: phản hồi không phải JSON hợp lệ", ex);
            }

            using (doc)
            {
                if (!doc.RootElement.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Array)
                {
                    throw new SourceParseException("Artificial Analysis: thiếu mục data");
                }

                foreach (var m in data.EnumerateArray())
                {
                    if (!m.TryGetProperty("name", out var name) || name.ValueKind != JsonValueKind.String
                        || !m.TryGetProperty("evaluations", out var ev))
                    {
                        throw new SourceParseException("Artificial Analysis: model thiếu name/evaluations");
                    }

                    if (!ev.TryGetProperty("artificial_analysis_intelligence_index", out var idx) || idx.ValueKind != JsonValueKind.Number)
                    {
                        continue;
                    }

                    string? creator = null;
                    if (m.TryGetProperty("model_creator", out var mc) && mc.ValueKind == JsonValueKind.Object
                        && mc.TryGetProperty("name", out var cn) && cn.ValueKind == JsonValueKind.String)
                    {
                        creator = cn.GetString();
                    }

                    scored.Add((name.GetString()!, idx.GetDouble(), creator));
                }
            }
        }

        if (scored.Count < MinScored)
        {
            throw new SourceParseException($"Artificial Analysis: chỉ {scored.Count} model có Intelligence Index, cần ít nhất {MinScored}");
        }

        return scored.OrderByDescending(s => s.Index)
            .Take(MaxEntries)
            .Select((s, i) => new BoardEntry(
                i + 1,
                s.Name,
                s.Index,
                "score",
                s.Creator is null ? new Dictionary<string, string>() : new Dictionary<string, string> { ["creator"] = s.Creator }))
            .ToList();
    }

    private static bool HasMore(string body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            return doc.RootElement.TryGetProperty("pagination", out var p)
                && p.TryGetProperty("has_more", out var h)
                && h.ValueKind == JsonValueKind.True;
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
