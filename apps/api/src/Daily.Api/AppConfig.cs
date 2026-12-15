namespace Daily.Api;

public sealed record AppConfig(string SqlitePath, string OpenCodeDataUrl, string CorsOrigin)
{
    public int TimeoutSeconds => 30;
}

public static class AppConfigLoader
{
    public const string DefaultSqliteRelative = "apps/api/data/daily.db";
    public const string DefaultOpenCodeUrl = "https://opencode.ai/data/index.json";
    public const string DefaultCors = "http://localhost:5173";

    public static AppConfig Load(IConfiguration configuration, string contentRoot)
    {
        var sqlite = configuration["SQLITE_PATH"];
        if (string.IsNullOrWhiteSpace(sqlite))
        {
            sqlite = DefaultSqliteRelative;
        }

        if (!Path.IsPathRooted(sqlite))
        {
            sqlite = Path.Combine(FindRepoRoot(contentRoot), sqlite);
        }

        var url = configuration["OPENCODE_DATA_URL"];
        if (string.IsNullOrWhiteSpace(url))
        {
            url = DefaultOpenCodeUrl;
        }

        var cors = configuration["CORS_ORIGIN"];
        if (string.IsNullOrWhiteSpace(cors))
        {
            cors = DefaultCors;
        }

        return new AppConfig(sqlite, url, cors);
    }

    public static string FindRepoRoot(string start)
    {
        var dir = new DirectoryInfo(start);
        while (dir is not null)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "apps", "api"))
                && Directory.Exists(Path.Combine(dir.FullName, "apps", "web")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        return Directory.GetCurrentDirectory();
    }
}
