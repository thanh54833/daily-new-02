using System.Text.Json.Nodes;

namespace Daily.Api.Tests;

public static class Documents
{
    public static string FixturePath()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "fixtures", "opencode-index.json");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException("Không thấy fixtures/opencode-index.json");
    }

    public static string Rich() => File.ReadAllText(FixturePath());

    public static string Minimal() => """
        {
          "updatedAt": "2026-12-15T04:11:00.000Z",
          "summary": "s",
          "leaderboard": { "pastWeek": [], "pastDay": [] },
          "dailyTokens": [],
          "dailyUniqueUsers": [],
          "weeklyTokens": [],
          "weeklyUniqueUsers": [],
          "weeklyRetention": [],
          "sessionCost": [],
          "tokenPricesUsdPer1M": [],
          "cacheRatio": [],
          "marketShare": [],
          "weeklyMarketShare": [],
          "countries": []
        }
        """;

    public static string Remove(string path)
    {
        var root = JsonNode.Parse(Minimal())!.AsObject();
        if (!path.Contains('.', StringComparison.Ordinal))
        {
            root.Remove(path);
            return root.ToJsonString();
        }

        var parts = path.Split('.');
        root[parts[0]]!.AsObject().Remove(parts[1]);
        return root.ToJsonString();
    }
}
