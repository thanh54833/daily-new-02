using System.Text.Json;
using Daily.Domain;

namespace Daily.Application;

public static class OpenCodeMapper
{
    public static SnapshotDetail Map(SnapshotRecord row)
    {
        try
        {
            OpenCodeValidator.Validate(row.Payload);
            using var document = JsonDocument.Parse(row.Payload);
            var root = document.RootElement;
            var page = "";
            if (root.TryGetProperty("page", out var pageElement) && pageElement.ValueKind == JsonValueKind.String)
            {
                page = pageElement.GetString()!;
            }

            var leaderboard = root.GetProperty("leaderboard");
            return new SnapshotDetail(
                row.Id,
                row.CollectedAt,
                row.UpstreamUpdatedAt,
                row.Summary,
                page,
                new Leaderboard(
                    MapLeaderboard(leaderboard.GetProperty("pastWeek")),
                    MapLeaderboard(leaderboard.GetProperty("pastDay"))),
                MapSeries(root.GetProperty("dailyTokens")),
                MapSeries(root.GetProperty("weeklyTokens")),
                MapSeries(root.GetProperty("dailyUniqueUsers")),
                MapSeries(root.GetProperty("weeklyUniqueUsers")),
                MapRetention(root.GetProperty("weeklyRetention")),
                MapSessionCost(root.GetProperty("sessionCost")),
                MapPrices(root.GetProperty("tokenPricesUsdPer1M")),
                MapCache(root.GetProperty("cacheRatio")),
                MapMarket(root.GetProperty("marketShare")),
                MapMarket(root.GetProperty("weeklyMarketShare")),
                MapCountries(root.GetProperty("countries")));
        }
        catch (DocumentInvalidException exception)
        {
            throw new FormatException("Snapshot đã lưu không còn hợp lệ.", exception);
        }
    }

    private static IReadOnlyList<LeaderboardEntry> MapLeaderboard(JsonElement array)
    {
        var entries = new List<LeaderboardEntry>();
        foreach (var item in array.EnumerateArray())
        {
            decimal? change = null;
            if (item.TryGetProperty("changePercent", out var changeElement)
                && changeElement.ValueKind != JsonValueKind.Null)
            {
                change = changeElement.GetDecimal();
            }

            entries.Add(new LeaderboardEntry(
                item.GetProperty("rank").GetInt32(),
                item.GetProperty("model").GetString()!,
                item.GetProperty("name").GetString()!,
                item.GetProperty("lab").GetString()!,
                item.GetProperty("page").GetString()!,
                JsonValues.UnsignedInteger(item.GetProperty("tokens")),
                change));
        }

        return entries;
    }

    private static IReadOnlyList<SeriesPoint> MapSeries(JsonElement array)
    {
        var points = new List<SeriesPoint>();
        foreach (var item in array.EnumerateArray())
        {
            var models = new Dictionary<string, string>();
            foreach (var property in item.GetProperty("models").EnumerateObject())
            {
                models[property.Name] = JsonValues.UnsignedInteger(property.Value);
            }

            points.Add(new SeriesPoint(
                item.GetProperty("date").GetString()!,
                JsonValues.UnsignedInteger(item.GetProperty("total")),
                models));
        }

        return points;
    }

    private static IReadOnlyList<RetentionEntry> MapRetention(JsonElement array)
    {
        var entries = new List<RetentionEntry>();
        foreach (var item in array.EnumerateArray())
        {
            entries.Add(new RetentionEntry(
                item.GetProperty("rank").GetInt32(),
                item.GetProperty("model").GetString()!,
                item.GetProperty("name").GetString()!,
                item.GetProperty("page").GetString()!,
                item.GetProperty("retentionPercent").GetDecimal(),
                JsonValues.UnsignedInteger(item.GetProperty("eligibleUserWeeks")),
                JsonValues.UnsignedInteger(item.GetProperty("retainedUserWeeks"))));
        }

        return entries;
    }

    private static IReadOnlyList<SessionCostEntry> MapSessionCost(JsonElement array)
    {
        var entries = new List<SessionCostEntry>();
        foreach (var item in array.EnumerateArray())
        {
            entries.Add(new SessionCostEntry(
                item.GetProperty("model").GetString()!,
                item.GetProperty("costPerSessionUsd").GetDecimal(),
                JsonValues.UnsignedInteger(item.GetProperty("tokensPerSession"))));
        }

        return entries;
    }

    private static IReadOnlyList<TokenPriceEntry> MapPrices(JsonElement array)
    {
        var entries = new List<TokenPriceEntry>();
        foreach (var item in array.EnumerateArray())
        {
            entries.Add(new TokenPriceEntry(
                item.GetProperty("model").GetString()!,
                item.GetProperty("input").GetDecimal(),
                item.GetProperty("output").GetDecimal(),
                item.GetProperty("cachedInput").GetDecimal()));
        }

        return entries;
    }

    private static IReadOnlyList<CacheRatioEntry> MapCache(JsonElement array)
    {
        var entries = new List<CacheRatioEntry>();
        foreach (var item in array.EnumerateArray())
        {
            entries.Add(new CacheRatioEntry(
                item.GetProperty("model").GetString()!,
                item.GetProperty("cachedInputPercent").GetDecimal(),
                JsonValues.UnsignedInteger(item.GetProperty("cachedInputTokens")),
                JsonValues.UnsignedInteger(item.GetProperty("uncachedInputTokens"))));
        }

        return entries;
    }

    private static IReadOnlyList<MarketSharePoint> MapMarket(JsonElement array)
    {
        var points = new List<MarketSharePoint>();
        foreach (var item in array.EnumerateArray())
        {
            var labs = new List<LabShare>();
            foreach (var lab in item.GetProperty("labs").EnumerateArray())
            {
                labs.Add(new LabShare(
                    lab.GetProperty("lab").GetString()!,
                    JsonValues.UnsignedInteger(lab.GetProperty("tokens")),
                    lab.GetProperty("sharePercent").GetDecimal()));
            }

            points.Add(new MarketSharePoint(
                item.GetProperty("date").GetString()!,
                JsonValues.UnsignedInteger(item.GetProperty("tokens")),
                labs));
        }

        return points;
    }

    private static IReadOnlyList<CountryEntry> MapCountries(JsonElement array)
    {
        var entries = new List<CountryEntry>();
        foreach (var item in array.EnumerateArray())
        {
            entries.Add(new CountryEntry(
                item.GetProperty("rank").GetInt32(),
                item.GetProperty("country").GetString()!,
                JsonValues.UnsignedInteger(item.GetProperty("tokens")),
                item.GetProperty("sharePercent").GetDecimal()));
        }

        return entries;
    }
}
