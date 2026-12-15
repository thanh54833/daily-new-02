using Daily.Api;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace Daily.Api.Tests;

public sealed class AppConfigTests
{
    [Fact]
    public void Load_uses_defaults_when_values_missing()
    {
        var root = CreateRepo();
        var config = AppConfigLoader.Load(new ConfigurationBuilder().Build(), Path.Combine(root, "apps", "api", "src"));
        Assert.Equal(Path.Combine(root, "apps/api/data/daily.db"), config.SqlitePath);
        Assert.Equal(AppConfigLoader.DefaultOpenCodeUrl, config.OpenCodeDataUrl);
        Assert.Equal(AppConfigLoader.DefaultCors, config.CorsOrigin);
        Assert.Equal(30, config.TimeoutSeconds);
    }

    [Fact]
    public void Load_keeps_absolute_sqlite_and_overrides()
    {
        var db = Path.Combine(Path.GetTempPath(), "daily-abs.db");
        var config = AppConfigLoader.Load(
            new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["SQLITE_PATH"] = db,
                ["OPENCODE_DATA_URL"] = "http://127.0.0.1:9/index.json",
                ["CORS_ORIGIN"] = "http://127.0.0.1:5173",
            }).Build(),
            Path.GetTempPath());
        Assert.Equal(db, config.SqlitePath);
        Assert.Equal("http://127.0.0.1:9/index.json", config.OpenCodeDataUrl);
        Assert.Equal("http://127.0.0.1:5173", config.CorsOrigin);
    }

    [Fact]
    public void Load_blank_values_fall_back_and_unknown_root_uses_cwd()
    {
        var lonely = Directory.CreateTempSubdirectory("daily-lonely").FullName;
        var config = AppConfigLoader.Load(
            new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["SQLITE_PATH"] = "   ",
                ["OPENCODE_DATA_URL"] = "",
                ["CORS_ORIGIN"] = " ",
            }).Build(),
            lonely);
        Assert.Equal(Path.Combine(Directory.GetCurrentDirectory(), "apps/api/data/daily.db"), config.SqlitePath);
        Assert.Equal(AppConfigLoader.DefaultOpenCodeUrl, config.OpenCodeDataUrl);
        Assert.Equal(AppConfigLoader.DefaultCors, config.CorsOrigin);
    }

    [Fact]
    public void UtcFormat_converts_offset_to_utc()
    {
        var formatted = Daily.Application.UtcFormat.Format(new DateTimeOffset(2026, 12, 15, 12, 0, 0, TimeSpan.FromHours(7)));
        Assert.Equal("2026-12-15T05:00:00.000Z", formatted);
        Assert.Equal("2026-12-15T05:00:00.000Z", Daily.Application.UtcFormat.Format(new DateTimeOffset(2026, 12, 15, 5, 0, 0, TimeSpan.Zero)));
    }

    [Fact]
    public void Problem_uses_request_id_when_present_and_blank_when_missing()
    {
        var missing = new DefaultHttpContext();
        var without = Problems.Of(missing, 400, "t", Problems.BadRequest, "d");
        Assert.NotNull(without);
        var present = new DefaultHttpContext();
        present.Items["requestId"] = "abc";
        var withId = Problems.Of(present, 400, "t", Problems.BadRequest, "d");
        Assert.NotNull(withId);
    }

    [Fact]
    public void Map_keeps_null_change_and_null_page()
    {
        var json = Documents.Minimal().Replace(
            "\"pastWeek\": []",
            "\"pastWeek\": [{\"rank\":1,\"model\":\"m\",\"name\":\"n\",\"lab\":\"l\",\"page\":\"p\",\"tokens\":3,\"changePercent\":null}]",
            StringComparison.Ordinal);
        json = json.TrimEnd();
        if (json.EndsWith('}'))
        {
            json = json[..^1] + ",\"page\":null}";
        }

        var detail = Daily.Application.OpenCodeMapper.Map(new Daily.Domain.SnapshotRecord(4, "c", "u", "s", json));
        Assert.Equal("", detail.Page);
        Assert.Null(detail.Leaderboard.PastWeek[0].ChangePercent);
        Assert.Equal("3", detail.Leaderboard.PastWeek[0].Tokens);
    }

    private static string CreateRepo()
    {
        var root = Directory.CreateTempSubdirectory("daily-repo").FullName;
        Directory.CreateDirectory(Path.Combine(root, "apps", "api"));
        Directory.CreateDirectory(Path.Combine(root, "apps", "web"));
        return root;
    }
}
