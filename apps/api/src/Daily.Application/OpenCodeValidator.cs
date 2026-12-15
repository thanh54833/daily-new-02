using System.Globalization;
using System.Text.Json;

namespace Daily.Application;

public sealed record ValidatedOpenCode(string UpstreamUpdatedAt, string Summary);

public static class OpenCodeValidator
{
    private static readonly string[] SeriesNames =
    [
        "dailyTokens",
        "dailyUniqueUsers",
        "weeklyTokens",
        "weeklyUniqueUsers",
    ];

    public static ValidatedOpenCode Validate(string json)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json);
        }
        catch (JsonException)
        {
            throw new DocumentInvalidException("JSON không hợp lệ.");
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                throw new DocumentInvalidException("JSON gốc phải là object.");
            }

            var updatedAt = RequireString(root, "updatedAt", "updatedAt");
            var summary = RequireString(root, "summary", "summary");
            if (root.TryGetProperty("page", out var page)
                && page.ValueKind is not (JsonValueKind.String or JsonValueKind.Null))
            {
                throw new DocumentInvalidException("page phải là chuỗi.");
            }

            if (!root.TryGetProperty("leaderboard", out var leaderboard))
            {
                throw new DocumentInvalidException("leaderboard là bắt buộc.");
            }

            if (leaderboard.ValueKind != JsonValueKind.Object)
            {
                throw new DocumentInvalidException("leaderboard phải là object.");
            }

            ValidateLeaderboard(leaderboard, "pastWeek", requireChange: true);
            ValidateLeaderboard(leaderboard, "pastDay", requireChange: false);
            foreach (var name in SeriesNames)
            {
                ValidateSeries(RequireArray(root, name, name), name);
            }

            ValidateRetention(RequireArray(root, "weeklyRetention", "weeklyRetention"));
            ValidateSessionCost(RequireArray(root, "sessionCost", "sessionCost"));
            ValidatePrices(RequireArray(root, "tokenPricesUsdPer1M", "tokenPricesUsdPer1M"));
            ValidateCache(RequireArray(root, "cacheRatio", "cacheRatio"));
            ValidateMarket(RequireArray(root, "marketShare", "marketShare"), "marketShare");
            ValidateMarket(RequireArray(root, "weeklyMarketShare", "weeklyMarketShare"), "weeklyMarketShare");
            ValidateCountries(RequireArray(root, "countries", "countries"));
            return new ValidatedOpenCode(updatedAt, summary);
        }
    }

    private static void ValidateLeaderboard(JsonElement leaderboard, string name, bool requireChange)
    {
        var path = $"leaderboard.{name}";
        var array = RequireArray(leaderboard, name, path);
        var index = 0;
        foreach (var item in array.EnumerateArray())
        {
            var itemPath = $"{path}[{index}]";
            RequireObject(item, itemPath);
            RequireRank(item, itemPath);
            RequireString(item, "model", $"{itemPath}.model");
            RequireString(item, "name", $"{itemPath}.name");
            RequireString(item, "lab", $"{itemPath}.lab");
            RequireString(item, "page", $"{itemPath}.page");
            RequireToken(item, "tokens", $"{itemPath}.tokens");
            if (requireChange)
            {
                RequireDecimalOrNull(item, "changePercent", $"{itemPath}.changePercent");
            }
            else if (item.TryGetProperty("changePercent", out var change))
            {
                EnsureDecimalOrNull(change, $"{itemPath}.changePercent");
            }

            index++;
        }
    }

    private static void ValidateSeries(JsonElement array, string path)
    {
        var index = 0;
        foreach (var item in array.EnumerateArray())
        {
            var itemPath = $"{path}[{index}]";
            RequireObject(item, itemPath);
            RequireString(item, "date", $"{itemPath}.date");
            RequireToken(item, "total", $"{itemPath}.total");
            var modelsPath = $"{itemPath}.models";
            if (!item.TryGetProperty("models", out var models))
            {
                throw new DocumentInvalidException($"{modelsPath} là bắt buộc.");
            }

            if (models.ValueKind != JsonValueKind.Object)
            {
                throw new DocumentInvalidException($"{modelsPath} phải là object.");
            }

            foreach (var property in models.EnumerateObject())
            {
                if (!JsonValues.IsUnsignedInteger(property.Value))
                {
                    throw new DocumentInvalidException($"{modelsPath}.{property.Name} phải là số nguyên không dấu.");
                }
            }

            index++;
        }
    }

    private static void ValidateRetention(JsonElement array)
    {
        var index = 0;
        foreach (var item in array.EnumerateArray())
        {
            var itemPath = $"weeklyRetention[{index}]";
            RequireObject(item, itemPath);
            RequireRank(item, itemPath);
            RequireString(item, "model", $"{itemPath}.model");
            RequireString(item, "name", $"{itemPath}.name");
            RequireString(item, "page", $"{itemPath}.page");
            RequireDecimal(item, "retentionPercent", itemPath);
            RequireToken(item, "eligibleUserWeeks", $"{itemPath}.eligibleUserWeeks");
            RequireToken(item, "retainedUserWeeks", $"{itemPath}.retainedUserWeeks");
            index++;
        }
    }

    private static void ValidateSessionCost(JsonElement array)
    {
        var index = 0;
        foreach (var item in array.EnumerateArray())
        {
            var itemPath = $"sessionCost[{index}]";
            RequireObject(item, itemPath);
            RequireString(item, "model", $"{itemPath}.model");
            RequireDecimal(item, "costPerSessionUsd", itemPath);
            RequireToken(item, "tokensPerSession", $"{itemPath}.tokensPerSession");
            index++;
        }
    }

    private static void ValidatePrices(JsonElement array)
    {
        var index = 0;
        foreach (var item in array.EnumerateArray())
        {
            var itemPath = $"tokenPricesUsdPer1M[{index}]";
            RequireObject(item, itemPath);
            RequireString(item, "model", $"{itemPath}.model");
            RequireDecimal(item, "input", itemPath);
            RequireDecimal(item, "output", itemPath);
            RequireDecimal(item, "cachedInput", itemPath);
            index++;
        }
    }

    private static void ValidateCache(JsonElement array)
    {
        var index = 0;
        foreach (var item in array.EnumerateArray())
        {
            var itemPath = $"cacheRatio[{index}]";
            RequireObject(item, itemPath);
            RequireString(item, "model", $"{itemPath}.model");
            RequireDecimal(item, "cachedInputPercent", itemPath);
            RequireToken(item, "cachedInputTokens", $"{itemPath}.cachedInputTokens");
            RequireToken(item, "uncachedInputTokens", $"{itemPath}.uncachedInputTokens");
            index++;
        }
    }

    private static void ValidateMarket(JsonElement array, string path)
    {
        var index = 0;
        foreach (var item in array.EnumerateArray())
        {
            var itemPath = $"{path}[{index}]";
            RequireObject(item, itemPath);
            RequireString(item, "date", $"{itemPath}.date");
            RequireToken(item, "tokens", $"{itemPath}.tokens");
            var labsPath = $"{itemPath}.labs";
            if (!item.TryGetProperty("labs", out var labs))
            {
                throw new DocumentInvalidException($"{labsPath} là bắt buộc.");
            }

            if (labs.ValueKind != JsonValueKind.Array)
            {
                throw new DocumentInvalidException($"{labsPath} phải là mảng.");
            }

            var labIndex = 0;
            foreach (var lab in labs.EnumerateArray())
            {
                var labPath = $"{labsPath}[{labIndex}]";
                RequireObject(lab, labPath);
                RequireString(lab, "lab", $"{labPath}.lab");
                RequireToken(lab, "tokens", $"{labPath}.tokens");
                RequireDecimal(lab, "sharePercent", labPath);
                labIndex++;
            }

            index++;
        }
    }

    private static void ValidateCountries(JsonElement array)
    {
        var index = 0;
        foreach (var item in array.EnumerateArray())
        {
            var itemPath = $"countries[{index}]";
            RequireObject(item, itemPath);
            RequireRank(item, itemPath);
            RequireString(item, "country", $"{itemPath}.country");
            RequireToken(item, "tokens", $"{itemPath}.tokens");
            RequireDecimal(item, "sharePercent", itemPath);
            index++;
        }
    }

    private static JsonElement RequireArray(JsonElement parent, string name, string path)
    {
        if (!parent.TryGetProperty(name, out var value))
        {
            throw new DocumentInvalidException($"{path} là bắt buộc.");
        }

        if (value.ValueKind != JsonValueKind.Array)
        {
            throw new DocumentInvalidException($"{path} phải là mảng.");
        }

        return value;
    }

    private static void RequireObject(JsonElement element, string path)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            throw new DocumentInvalidException($"{path} phải là object.");
        }
    }

    private static string RequireString(JsonElement parent, string name, string path)
    {
        if (!parent.TryGetProperty(name, out var value))
        {
            throw new DocumentInvalidException($"{path} là bắt buộc.");
        }

        if (value.ValueKind != JsonValueKind.String)
        {
            throw new DocumentInvalidException($"{path} phải là chuỗi.");
        }

        return value.GetString()!;
    }

    private static void RequireRank(JsonElement parent, string itemPath)
    {
        var path = $"{itemPath}.rank";
        if (!parent.TryGetProperty("rank", out var value))
        {
            throw new DocumentInvalidException($"{path} là bắt buộc.");
        }

        if (!JsonValues.IsUnsignedInteger(value)
            || !int.TryParse(value.GetRawText(), NumberStyles.None, CultureInfo.InvariantCulture, out _))
        {
            throw new DocumentInvalidException($"{path} phải là số nguyên không dấu.");
        }
    }

    private static void RequireToken(JsonElement parent, string name, string path)
    {
        if (!parent.TryGetProperty(name, out var value))
        {
            throw new DocumentInvalidException($"{path} là bắt buộc.");
        }

        if (!JsonValues.IsUnsignedInteger(value))
        {
            throw new DocumentInvalidException($"{path} phải là số nguyên không dấu.");
        }
    }

    private static void RequireDecimal(JsonElement parent, string name, string itemPath)
    {
        var path = $"{itemPath}.{name}";
        if (!parent.TryGetProperty(name, out var value))
        {
            throw new DocumentInvalidException($"{path} là bắt buộc.");
        }

        if (value.ValueKind != JsonValueKind.Number || !value.TryGetDecimal(out _))
        {
            throw new DocumentInvalidException($"{path} phải là số.");
        }
    }

    private static void RequireDecimalOrNull(JsonElement parent, string name, string path)
    {
        if (!parent.TryGetProperty(name, out var value))
        {
            throw new DocumentInvalidException($"{path} là bắt buộc.");
        }

        EnsureDecimalOrNull(value, path);
    }

    private static void EnsureDecimalOrNull(JsonElement value, string path)
    {
        if (value.ValueKind == JsonValueKind.Null)
        {
            return;
        }

        if (value.ValueKind != JsonValueKind.Number || !value.TryGetDecimal(out _))
        {
            throw new DocumentInvalidException($"{path} phải là số hoặc null.");
        }
    }
}
