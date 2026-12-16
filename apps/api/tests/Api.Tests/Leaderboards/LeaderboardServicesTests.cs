using Api.Features.Leaderboards;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace Api.Tests.Leaderboards;

public class LeaderboardServicesTests
{
    private sealed class Env : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Test";
        public string ApplicationName { get; set; } = "Api.Tests";
        public string ContentRootPath { get; set; } = Path.GetTempPath();
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private static string[] SourceIds(Dictionary<string, string?> settings)
    {
        settings["Leaderboard:ConnectionString"] = "Data Source=:memory:";
        settings["Leaderboard:SchedulerEnabled"] = "false";
        var config = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddLeaderboards(config, new Env());
        using var provider = services.BuildServiceProvider();
        return provider.GetServices<ILeaderboardSource>().Select(s => s.Id).ToArray();
    }

    [Fact]
    public void Always_registers_opencode_openrouter_and_arena()
    {
        var ids = SourceIds([]);
        Assert.Contains("opencode", ids);
        Assert.Contains("openrouter", ids);
        Assert.Contains("arena", ids);
    }

    [Fact]
    public void GitHub_needs_at_least_one_repo()
    {
        Assert.DoesNotContain("github", SourceIds([]));
        Assert.Contains("github", SourceIds(new() { ["Leaderboard:GitHub:Repos:0"] = "ollama/ollama" }));
    }

    [Fact]
    public void ArtificialAnalysis_is_off_without_api_key_and_on_with_it()
    {
        Assert.DoesNotContain("artificialanalysis", SourceIds([]));
        Assert.DoesNotContain("artificialanalysis", SourceIds(new() { ["Leaderboard:ArtificialAnalysis:ApiKey"] = "  " }));
        Assert.Contains("artificialanalysis", SourceIds(new() { ["Leaderboard:ArtificialAnalysis:ApiKey"] = "k" }));
    }

    [Fact]
    public void Interval_can_be_overridden_per_source()
    {
        var settings = new Dictionary<string, string?>
        {
            ["Leaderboard:ConnectionString"] = "Data Source=:memory:",
            ["Leaderboard:SchedulerEnabled"] = "false",
            ["Leaderboard:Sources:arena:IntervalMinutes"] = "45",
        };
        var config = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddLeaderboards(config, new Env());
        using var provider = services.BuildServiceProvider();
        Assert.Equal(TimeSpan.FromMinutes(45), provider.GetServices<ILeaderboardSource>().Single(s => s.Id == "arena").Interval);
    }
}
