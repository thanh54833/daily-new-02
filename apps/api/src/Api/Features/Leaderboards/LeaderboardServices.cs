using Api.Features.Arena;
using Api.Features.ArtificialAnalysis;
using Api.Features.GitHub;
using Api.Features.OpenCode;
using Api.Features.OpenRouter;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Api.Features.Leaderboards;

public static class LeaderboardServices
{
    public const string HttpClientName = "leaderboard";

    public static IServiceCollection AddLeaderboards(this IServiceCollection services, IConfiguration config, IHostEnvironment env)
    {
        var connectionString = config["Leaderboard:ConnectionString"];
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            var dir = Path.Combine(env.ContentRootPath, "data");
            Directory.CreateDirectory(dir);
            connectionString = $"Data Source={Path.Combine(dir, "leaderboard.db")}";
        }

        services.TryAddSingleton(TimeProvider.System);
        services.AddDbContextFactory<LeaderboardDb>(o => o.UseSqlite(connectionString));
        services.AddSingleton<SnapshotStore>();
        services.AddSingleton<IngestionRunner>();
        services.AddSingleton<RefreshCooldown>();

        services.AddHttpClient(HttpClientName, c =>
        {
            c.Timeout = TimeSpan.FromSeconds(30);
            c.DefaultRequestHeaders.UserAgent.ParseAdd("daily-new-leaderboard/1.0");
        }).ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(5) });

        services.AddSingleton<ILeaderboardSource>(sp => new OpenCodeSource(
            sp.GetRequiredService<IHttpClientFactory>().CreateClient(HttpClientName), IntervalFor(config, "opencode")));
        services.AddSingleton<ILeaderboardSource>(sp => new OpenRouterSource(
            sp.GetRequiredService<IHttpClientFactory>().CreateClient(HttpClientName), IntervalFor(config, "openrouter")));

        services.AddSingleton<ILeaderboardSource>(sp => new ArenaSource(
            sp.GetRequiredService<IHttpClientFactory>().CreateClient(HttpClientName), IntervalFor(config, "arena")));

        // GitHub: bật khi có ít nhất một repo; token (user-secrets) là tuỳ chọn nhưng nên có để khỏi bị giới hạn 60 request/giờ.
        var repos = (config.GetSection("Leaderboard:GitHub:Repos").Get<string[]>() ?? [])
            .Where(r => !string.IsNullOrWhiteSpace(r)).ToArray();
        if (repos.Length > 0)
        {
            var token = config["Leaderboard:GitHub:Token"];
            services.AddSingleton<ILeaderboardSource>(sp => new GitHubStarsSource(
                sp.GetRequiredService<IHttpClientFactory>().CreateClient(HttpClientName), repos, token, IntervalFor(config, "github")));
        }

        // Artificial Analysis: chỉ bật khi có API key (miễn phí, tạo trên Insights Platform).
        var aaKey = config["Leaderboard:ArtificialAnalysis:ApiKey"];
        if (!string.IsNullOrWhiteSpace(aaKey))
        {
            services.AddSingleton<ILeaderboardSource>(sp => new ArtificialAnalysisSource(
                sp.GetRequiredService<IHttpClientFactory>().CreateClient(HttpClientName), aaKey, IntervalFor(config, "artificialanalysis")));
        }

        if (config.GetValue("Leaderboard:SchedulerEnabled", true))
        {
            services.AddHostedService<LeaderboardScheduler>();
        }

        return services;
    }

    public static void InitializeLeaderboardDb(this IServiceProvider services)
    {
        using var db = services.GetRequiredService<IDbContextFactory<LeaderboardDb>>().CreateDbContext();
        db.Database.EnsureCreated();
    }

    private static TimeSpan? IntervalFor(IConfiguration config, string id)
    {
        var minutes = config.GetValue<int?>($"Leaderboard:Sources:{id}:IntervalMinutes");
        return minutes is > 0 ? TimeSpan.FromMinutes(minutes.Value) : null;
    }
}
