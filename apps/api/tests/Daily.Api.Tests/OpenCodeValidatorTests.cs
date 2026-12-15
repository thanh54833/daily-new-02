using Daily.Application;

namespace Daily.Api.Tests;

public sealed class OpenCodeValidatorTests
{
    public static IEnumerable<object[]> RequiredBlocks() =>
    [
        ["updatedAt"],
        ["summary"],
        ["leaderboard"],
        ["leaderboard.pastWeek"],
        ["leaderboard.pastDay"],
        ["dailyTokens"],
        ["dailyUniqueUsers"],
        ["weeklyTokens"],
        ["weeklyUniqueUsers"],
        ["weeklyRetention"],
        ["sessionCost"],
        ["tokenPricesUsdPer1M"],
        ["cacheRatio"],
        ["marketShare"],
        ["weeklyMarketShare"],
        ["countries"],
    ];

    [Theory]
    [MemberData(nameof(RequiredBlocks))]
    public void Validate_missing_block_throws(string path)
    {
        var exception = Assert.Throws<DocumentInvalidException>(() => OpenCodeValidator.Validate(Documents.Remove(path)));
        Assert.Contains(path.Split('.').Last(), exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_minimal_and_rich_documents()
    {
        var minimal = OpenCodeValidator.Validate(Documents.Minimal());
        Assert.Equal("s", minimal.Summary);
        var rich = OpenCodeValidator.Validate(Documents.Rich());
        Assert.Equal("DeepSeek dẫn đầu", rich.Summary);
        Assert.Equal("2026-12-15T04:11:00.000Z", rich.UpstreamUpdatedAt);
    }

    [Fact]
    public void Validate_rejects_invalid_json_root_and_types()
    {
        Assert.Contains("JSON không hợp lệ", Assert.Throws<DocumentInvalidException>(() => OpenCodeValidator.Validate("{")).Message, StringComparison.Ordinal);
        Assert.Contains("object", Assert.Throws<DocumentInvalidException>(() => OpenCodeValidator.Validate("[]")).Message, StringComparison.Ordinal);

        var root = System.Text.Json.Nodes.JsonNode.Parse(Documents.Minimal())!.AsObject();
        root["dailyTokens"] = new System.Text.Json.Nodes.JsonObject();
        Assert.Contains("dailyTokens", Assert.Throws<DocumentInvalidException>(() => OpenCodeValidator.Validate(root.ToJsonString())).Message, StringComparison.Ordinal);

        root = System.Text.Json.Nodes.JsonNode.Parse(Documents.Minimal())!.AsObject();
        root["leaderboard"] = new System.Text.Json.Nodes.JsonArray();
        Assert.Contains("leaderboard", Assert.Throws<DocumentInvalidException>(() => OpenCodeValidator.Validate(root.ToJsonString())).Message, StringComparison.Ordinal);

        root = System.Text.Json.Nodes.JsonNode.Parse(Documents.Minimal())!.AsObject();
        root["page"] = 1;
        Assert.Contains("page", Assert.Throws<DocumentInvalidException>(() => OpenCodeValidator.Validate(root.ToJsonString())).Message, StringComparison.Ordinal);

        root = System.Text.Json.Nodes.JsonNode.Parse(Documents.Minimal())!.AsObject();
        root["updatedAt"] = 1;
        Assert.Contains("updatedAt", Assert.Throws<DocumentInvalidException>(() => OpenCodeValidator.Validate(root.ToJsonString())).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_leaderboard_items_and_change_percent()
    {
        Assert.Null(Record.Exception(() => OpenCodeValidator.Validate(WithWeek("""{"rank":1,"model":"m","name":"n","lab":"l","page":"p","tokens":10,"changePercent":null}"""))));
        Assert.Contains("changePercent", Assert.Throws<DocumentInvalidException>(() => OpenCodeValidator.Validate(WithWeek("""{"rank":1,"model":"m","name":"n","lab":"l","page":"p","tokens":10}"""))).Message, StringComparison.Ordinal);
        Assert.Contains("changePercent", Assert.Throws<DocumentInvalidException>(() => OpenCodeValidator.Validate(WithWeek("""{"rank":1,"model":"m","name":"n","lab":"l","page":"p","tokens":10,"changePercent":"x"}"""))).Message, StringComparison.Ordinal);
        Assert.Contains("tokens", Assert.Throws<DocumentInvalidException>(() => OpenCodeValidator.Validate(WithWeek("""{"rank":1,"model":"m","name":"n","lab":"l","page":"p","changePercent":1}"""))).Message, StringComparison.Ordinal);
        Assert.Contains("tokens", Assert.Throws<DocumentInvalidException>(() => OpenCodeValidator.Validate(WithWeek("""{"rank":1,"model":"m","name":"n","lab":"l","page":"p","tokens":1.5,"changePercent":1}"""))).Message, StringComparison.Ordinal);
        var scientific = Documents.Minimal().Replace(
            "\"pastWeek\": []",
            "\"pastWeek\": [{\"rank\":1,\"model\":\"m\",\"name\":\"n\",\"lab\":\"l\",\"page\":\"p\",\"tokens\":1e2,\"changePercent\":1}]",
            StringComparison.Ordinal);
        Assert.Contains("tokens", Assert.Throws<DocumentInvalidException>(() => OpenCodeValidator.Validate(scientific)).Message, StringComparison.Ordinal);
        Assert.False(JsonValues.DigitsOnly(""));
        Assert.True(JsonValues.DigitsOnly("10"));
        using var number = System.Text.Json.JsonDocument.Parse("{\"rank\":1.5,\"text\":\"x\",\"huge\":999999999999}");
        Assert.False(JsonValues.IsUnsignedInteger(number.RootElement.GetProperty("text")));
        Assert.Contains("rank", Assert.Throws<DocumentInvalidException>(() => OpenCodeValidator.Validate(WithWeek("""{"rank":1.5,"model":"m","name":"n","lab":"l","page":"p","tokens":1,"changePercent":1}"""))).Message, StringComparison.Ordinal);
        Assert.Contains("rank", Assert.Throws<DocumentInvalidException>(() => OpenCodeValidator.Validate(WithWeek("""{"rank":999999999999,"model":"m","name":"n","lab":"l","page":"p","tokens":1,"changePercent":1}"""))).Message, StringComparison.Ordinal);
        Assert.Contains("rank", Assert.Throws<DocumentInvalidException>(() => OpenCodeValidator.Validate(WithWeek("""{"model":"m","name":"n","lab":"l","page":"p","tokens":1,"changePercent":1}"""))).Message, StringComparison.Ordinal);
        Assert.Contains("phải là object", Assert.Throws<DocumentInvalidException>(() => OpenCodeValidator.Validate(WithWeek("1"))).Message, StringComparison.Ordinal);
        Assert.Null(Record.Exception(() => OpenCodeValidator.Validate(WithDay("""{"rank":1,"model":"m","name":"n","lab":"l","page":"p","tokens":2}"""))));
        Assert.Null(Record.Exception(() => OpenCodeValidator.Validate(WithDay("""{"rank":1,"model":"m","name":"n","lab":"l","page":"p","tokens":2,"changePercent":null}"""))));
        Assert.Contains("changePercent", Assert.Throws<DocumentInvalidException>(() => OpenCodeValidator.Validate(WithDay("""{"rank":1,"model":"m","name":"n","lab":"l","page":"p","tokens":2,"changePercent":[]}"""))).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_series_market_and_other_rows()
    {
        Assert.Null(Record.Exception(() => OpenCodeValidator.Validate(WithSeries("dailyTokens", """{"date":"2026-12-14","total":0,"models":{}}"""))));
        Assert.Contains("models", Assert.Throws<DocumentInvalidException>(() => OpenCodeValidator.Validate(WithSeries("dailyTokens", """{"date":"2026-12-14","total":1}"""))).Message, StringComparison.Ordinal);
        Assert.Contains("models", Assert.Throws<DocumentInvalidException>(() => OpenCodeValidator.Validate(WithSeries("dailyTokens", """{"date":"2026-12-14","total":1,"models":[]}"""))).Message, StringComparison.Ordinal);
        Assert.Contains("deepseek", Assert.Throws<DocumentInvalidException>(() => OpenCodeValidator.Validate(WithSeries("dailyTokens", """{"date":"2026-12-14","total":1,"models":{"deepseek":1.2}}"""))).Message, StringComparison.Ordinal);
        Assert.Contains("phải là object", Assert.Throws<DocumentInvalidException>(() => OpenCodeValidator.Validate(WithSeries("weeklyTokens", "null"))).Message, StringComparison.Ordinal);

        Assert.Null(Record.Exception(() => OpenCodeValidator.Validate(WithSeries("marketShare", """{"date":"2026-12-14","tokens":1,"labs":[]}"""))));
        Assert.Contains("labs", Assert.Throws<DocumentInvalidException>(() => OpenCodeValidator.Validate(WithSeries("marketShare", """{"date":"2026-12-14","tokens":1}"""))).Message, StringComparison.Ordinal);
        Assert.Contains("labs", Assert.Throws<DocumentInvalidException>(() => OpenCodeValidator.Validate(WithSeries("marketShare", """{"date":"2026-12-14","tokens":1,"labs":{}}"""))).Message, StringComparison.Ordinal);
        Assert.Contains("sharePercent", Assert.Throws<DocumentInvalidException>(() => OpenCodeValidator.Validate(WithSeries("weeklyMarketShare", """{"date":"2026-12-08","tokens":1,"labs":[{"lab":"DeepSeek","tokens":1}]}"""))).Message, StringComparison.Ordinal);
        Assert.Contains("phải là object", Assert.Throws<DocumentInvalidException>(() => OpenCodeValidator.Validate(WithSeries("marketShare", """{"date":"2026-12-14","tokens":1,"labs":[1]}"""))).Message, StringComparison.Ordinal);

        Assert.Contains("retentionPercent", Assert.Throws<DocumentInvalidException>(() => OpenCodeValidator.Validate(WithSeries("weeklyRetention", """{"rank":1,"model":"m","name":"n","page":"p","eligibleUserWeeks":1,"retainedUserWeeks":1}"""))).Message, StringComparison.Ordinal);
        Assert.Contains("costPerSessionUsd", Assert.Throws<DocumentInvalidException>(() => OpenCodeValidator.Validate(WithSeries("sessionCost", """{"model":"m","tokensPerSession":1}"""))).Message, StringComparison.Ordinal);
        Assert.Contains("cachedInput", Assert.Throws<DocumentInvalidException>(() => OpenCodeValidator.Validate(WithSeries("tokenPricesUsdPer1M", """{"model":"m","input":0,"output":1}"""))).Message, StringComparison.Ordinal);
        Assert.Contains("uncachedInputTokens", Assert.Throws<DocumentInvalidException>(() => OpenCodeValidator.Validate(WithSeries("cacheRatio", """{"model":"m","cachedInputPercent":1,"cachedInputTokens":1}"""))).Message, StringComparison.Ordinal);
        Assert.Contains("country", Assert.Throws<DocumentInvalidException>(() => OpenCodeValidator.Validate(WithSeries("countries", """{"rank":1,"tokens":1,"sharePercent":1}"""))).Message, StringComparison.Ordinal);
        Assert.Contains("phải là số", Assert.Throws<DocumentInvalidException>(() => OpenCodeValidator.Validate(WithSeries("sessionCost", """{"model":"m","costPerSessionUsd":"no","tokensPerSession":1}"""))).Message, StringComparison.Ordinal);
    }

    private static string WithWeek(string item) => Put("pastWeek", item);

    private static string WithDay(string item) => Put("pastDay", item);

    private static string Put(string bucket, string item)
    {
        var root = System.Text.Json.Nodes.JsonNode.Parse(Documents.Minimal())!.AsObject();
        root["leaderboard"]![bucket] = new System.Text.Json.Nodes.JsonArray(System.Text.Json.Nodes.JsonNode.Parse(item));
        return root.ToJsonString();
    }

    private static string WithSeries(string name, string item)
    {
        var root = System.Text.Json.Nodes.JsonNode.Parse(Documents.Minimal())!.AsObject();
        root[name] = new System.Text.Json.Nodes.JsonArray(System.Text.Json.Nodes.JsonNode.Parse(item));
        return root.ToJsonString();
    }
}
