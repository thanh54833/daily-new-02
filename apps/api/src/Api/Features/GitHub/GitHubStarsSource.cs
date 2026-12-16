using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Api.Features.Leaderboards;

namespace Api.Features.GitHub;

/// <summary>Xếp hạng các repo đang theo dõi theo số sao GitHub (thay cho star-history.com, vốn chỉ là công cụ vẽ).</summary>
public sealed class GitHubStarsSource(HttpClient http, IReadOnlyList<string> repos, string? token, TimeSpan? interval = null) : ILeaderboardSource
{
    private const string BoardKey = "github/stars";
    private const int MaxDescription = 140;

    public string Id => "github";
    public string DisplayName => "GitHub";
    public TimeSpan Interval => interval ?? TimeSpan.FromHours(6);
    public IReadOnlyList<BoardInfo> Boards { get; } = [new(BoardKey, "Repo theo dõi, theo số sao")];

    public async Task<IReadOnlyList<BoardResult>> FetchAsync(CancellationToken ct)
    {
        var bodies = new List<string>();
        foreach (var repo in repos)
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, new Uri($"https://api.github.com/repos/{repo}"));
            req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
            req.Headers.Add("X-GitHub-Api-Version", "2022-11-28");
            if (!string.IsNullOrWhiteSpace(token))
            {
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }

            using var res = await http.SendAsync(req, ct);
            if (res.StatusCode == HttpStatusCode.NotFound)
            {
                throw new SourceParseException($"GitHub: không tìm thấy repo '{repo}' (kiểm tra Leaderboard:GitHub:Repos)");
            }

            if (res.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.TooManyRequests)
            {
                throw new SourceParseException("GitHub: hết quota API (60 request/giờ khi không có token); cấu hình Leaderboard:GitHub:Token trong user-secrets");
            }

            res.EnsureSuccessStatusCode();
            bodies.Add(await res.Content.ReadAsStringAsync(ct));
        }

        return [new BoardResult(BoardKey, Parse(bodies))];
    }

    public static IReadOnlyList<BoardEntry> Parse(IReadOnlyList<string> repoJsons)
    {
        var rows = new List<(string Name, double Stars, Dictionary<string, string> Extra)>();
        foreach (var json in repoJsons)
        {
            try
            {
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;
                if (!root.TryGetProperty("stargazers_count", out var stars) || stars.ValueKind != JsonValueKind.Number
                    || !root.TryGetProperty("full_name", out var name) || name.ValueKind != JsonValueKind.String)
                {
                    throw new SourceParseException("GitHub: phản hồi repo thiếu full_name/stargazers_count");
                }

                var extra = new Dictionary<string, string>();
                if (root.TryGetProperty("html_url", out var url) && url.ValueKind == JsonValueKind.String)
                {
                    extra["url"] = url.GetString()!;
                }

                if (root.TryGetProperty("language", out var lang) && lang.ValueKind == JsonValueKind.String)
                {
                    extra["language"] = lang.GetString()!;
                }

                if (root.TryGetProperty("description", out var desc) && desc.ValueKind == JsonValueKind.String)
                {
                    var text = desc.GetString()!;
                    extra["description"] = text.Length > MaxDescription ? text[..MaxDescription] : text;
                }

                rows.Add((name.GetString()!, stars.GetDouble(), extra));
            }
            catch (JsonException ex)
            {
                throw new SourceParseException("GitHub: phản hồi không phải JSON hợp lệ", ex);
            }
        }

        return rows.OrderByDescending(r => r.Stars)
            .Select((r, i) => new BoardEntry(i + 1, r.Name, r.Stars, "stars", r.Extra))
            .ToList();
    }
}
