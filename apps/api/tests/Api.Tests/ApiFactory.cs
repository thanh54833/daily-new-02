using Api.Features.Leaderboards;
using Api.Tests.Leaderboards;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Api.Tests;

/// <summary>Host test: không scheduler, không mạng, SQLite in-memory dùng chung, đồng hồ giả, nguồn giả.</summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _keeper;
    private readonly string _connectionString = $"Data Source=file:lb{Guid.NewGuid():N}?mode=memory&cache=shared";
    private readonly FakeSource[] _sources;

    public ApiFactory(params FakeSource[] sources)
    {
        _sources = sources.Length == 0 ? [new FakeSource()] : sources;
        _keeper = new SqliteConnection(_connectionString);
        _keeper.Open();
    }

    public FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 12, 16, 12, 0, 0, TimeSpan.Zero));

    public SnapshotStore Store => Services.GetRequiredService<SnapshotStore>();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("Leaderboard:ConnectionString", _connectionString);
        builder.UseSetting("Leaderboard:SchedulerEnabled", "false");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<ILeaderboardSource>();
            foreach (var s in _sources)
            {
                services.AddSingleton<ILeaderboardSource>(s);
            }

            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);
            services.AddSingleton<IStartupFilter>(new FakeRemoteIpFilter());
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _keeper.Dispose();
        }
    }

    /// <summary>TestServer không đặt RemoteIpAddress; mặc định 127.0.0.1, ghi đè bằng header X-Test-Remote-IP.</summary>
    private sealed class FakeRemoteIpFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) =>
            app =>
            {
                app.Use((HttpContext ctx, Func<Task> nxt) =>
                {
                    var ip = ctx.Request.Headers["X-Test-Remote-IP"].FirstOrDefault() ?? "127.0.0.1";
                    ctx.Connection.RemoteIpAddress = IPAddress.Parse(ip);
                    return nxt();
                });
                next(app);
            };
    }
}
