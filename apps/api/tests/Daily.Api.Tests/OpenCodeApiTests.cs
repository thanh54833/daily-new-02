using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Daily.Application;
using Daily.Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Daily.Api.Tests;

public sealed class ManualTimeProvider : TimeProvider
{
    public DateTimeOffset UtcNow { get; set; } = new(2026, 12, 15, 5, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => UtcNow;
}

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _directory = Directory.CreateTempSubdirectory("daily-api").FullName;

    public string DbPath => Path.Combine(_directory, "test.db");

    public ManualTimeProvider Clock { get; } = new();

    public StubHandler Handler { get; } = new();

    public HttpClient CreateApi()
    {
        var client = CreateClient();
        Services.GetRequiredService<OpenCodeTransport>().Handler = Handler;
        return client;
    }

    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
    {
        builder.UseSetting("SQLITE_PATH", DbPath);
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);
        });
    }
}

public sealed class OpenCodeApiTests : IDisposable
{
    private readonly ApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task Latest_is_empty_and_unknown_id_is_not_found()
    {
        using var client = _factory.CreateApi();
        var latest = await client.GetFromJsonAsync<JsonElement>("/api/sources/opencode/snapshots/latest");
        Assert.Equal(JsonValueKind.Null, latest.GetProperty("snapshot").ValueKind);
        Assert.False(string.IsNullOrWhiteSpace(latest.ToString()));

        var missing = await client.GetAsync("/api/sources/opencode/snapshots/999999");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        await AssertProblem(missing);

        var badId = await client.GetAsync("/api/sources/opencode/snapshots/abc");
        Assert.Equal(HttpStatusCode.BadRequest, badId.StatusCode);
        var zero = await client.GetAsync("/api/sources/opencode/snapshots/0");
        Assert.Equal(HttpStatusCode.BadRequest, zero.StatusCode);
    }

    [Fact]
    public async Task Collect_stores_exact_payload_and_maps_big_tokens()
    {
        using var client = _factory.CreateApi();
        _factory.Handler.Respond = (_, _) => Task.FromResult(Json(Documents.Rich()));
        var response = await client.PostAsync("/api/sources/opencode/collect", null);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("2026-12-15T05:00:00.000Z", created.GetProperty("collectedAt").GetString());
        Assert.Equal("DeepSeek dẫn đầu", created.GetProperty("summary").GetString());
        var id = created.GetProperty("id").GetInt64();

        var snapshot = await client.GetFromJsonAsync<JsonElement>($"/api/sources/opencode/snapshots/{id}");
        Assert.Equal("9007199254740993", snapshot.GetProperty("leaderboard").GetProperty("pastWeek")[0].GetProperty("tokens").GetString());
        Assert.Equal(-13, snapshot.GetProperty("leaderboard").GetProperty("pastWeek")[0].GetProperty("changePercent").GetDecimal());
        Assert.Equal(JsonValueKind.Null, snapshot.GetProperty("leaderboard").GetProperty("pastDay")[0].GetProperty("changePercent").ValueKind);
        Assert.Equal("https://opencode.ai/data/", snapshot.GetProperty("page").GetString());
        Assert.Equal("CN", snapshot.GetProperty("countries")[1].GetProperty("country").GetString());

        var stored = _factory.Services.GetRequiredService<ISnapshotStore>().Get(id);
        Assert.Equal(Documents.Rich(), stored!.Payload);
        Assert.True(response.Headers.Contains("X-Request-Id"));
    }

    [Fact]
    public async Task Collect_failure_does_not_insert_and_limit_orders_newest_first()
    {
        using var client = _factory.CreateApi();
        var before = _factory.Services.GetRequiredService<ISnapshotStore>().List(100).Count;

        _factory.Handler.Respond = (_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError));
        var upstream = await client.PostAsync("/api/sources/opencode/collect", null);
        Assert.Equal(HttpStatusCode.BadGateway, upstream.StatusCode);
        await AssertProblem(upstream);

        _factory.Handler.Respond = (_, _) => Task.FromException<HttpResponseMessage>(new HttpRequestException("down"));
        Assert.Equal(HttpStatusCode.BadGateway, (await client.PostAsync("/api/sources/opencode/collect", null)).StatusCode);

        _factory.Handler.Respond = (_, _) => Task.FromResult(Json("{"));
        var invalid = await client.PostAsync("/api/sources/opencode/collect", null);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, invalid.StatusCode);

        _factory.Handler.Respond = (_, _) => Task.FromResult(Json(Documents.Remove("countries")));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await client.PostAsync("/api/sources/opencode/collect", null)).StatusCode);
        Assert.Equal(before, _factory.Services.GetRequiredService<ISnapshotStore>().List(100).Count);

        _factory.Clock.UtcNow = new DateTimeOffset(2026, 12, 15, 5, 0, 0, TimeSpan.Zero);
        _factory.Handler.Respond = (_, _) => Task.FromResult(Json(Documents.Minimal()));
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsync("/api/sources/opencode/collect", null)).StatusCode);
        _factory.Clock.UtcNow = new DateTimeOffset(2026, 12, 15, 6, 0, 0, TimeSpan.Zero);
        var second = await client.PostAsync("/api/sources/opencode/collect", null);
        var secondId = (await second.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt64();

        var list = await client.GetFromJsonAsync<JsonElement>("/api/sources/opencode/snapshots");
        Assert.True(list.GetArrayLength() <= 20);
        Assert.Equal(secondId, list[0].GetProperty("id").GetInt64());
        Assert.Equal("2026-12-15T06:00:00.000Z", list[0].GetProperty("collectedAt").GetString());

        var zero = await client.GetAsync("/api/sources/opencode/snapshots?limit=0");
        var huge = await client.GetAsync("/api/sources/opencode/snapshots?limit=101");
        var text = await client.GetAsync("/api/sources/opencode/snapshots?limit=abc");
        Assert.Equal(HttpStatusCode.BadRequest, zero.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, huge.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, text.StatusCode);

        var one = await client.GetFromJsonAsync<JsonElement>("/api/sources/opencode/snapshots?limit=1");
        Assert.Equal(1, one.GetArrayLength());

        var page = await client.GetFromJsonAsync<JsonElement>($"/api/sources/opencode/snapshots/{secondId}");
        Assert.Equal("", page.GetProperty("page").GetString());
    }

    [Fact]
    public async Task Overlapping_collect_returns_conflict_and_one_row()
    {
        using var client = _factory.CreateApi();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var before = _factory.Services.GetRequiredService<ISnapshotStore>().List(100).Count;
        _factory.Handler.Respond = async (_, token) =>
        {
            entered.TrySetResult();
            await release.Task.WaitAsync(token);
            return Json(Documents.Minimal());
        };

        var first = client.PostAsync("/api/sources/opencode/collect", null);
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
        var second = await client.PostAsync("/api/sources/opencode/collect", null);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        release.TrySetResult();
        var completed = await first;
        Assert.Equal(HttpStatusCode.Created, completed.StatusCode);
        Assert.Equal(before + 1, _factory.Services.GetRequiredService<ISnapshotStore>().List(100).Count);
    }

    [Fact]
    public async Task Storage_and_corrupt_snapshot_return_500_and_cors_echoes_origin()
    {
        using var client = _factory.CreateApi();
        var store = _factory.Services.GetRequiredService<ISnapshotStore>();
        var id = store.Add(new NewSnapshot("2026-12-15T01:00:00.000Z", "u", "bad", "{"));
        var corrupt = await client.GetAsync($"/api/sources/opencode/snapshots/{id}");
        Assert.Equal(HttpStatusCode.InternalServerError, corrupt.StatusCode);
        await AssertProblem(corrupt);

        var throwing = new ThrowingStore(store);
        using var broken = new ThrowingFactory(throwing);
        using var brokenClient = broken.CreateClient();
        broken.Services.GetRequiredService<OpenCodeTransport>().Handler = new StubHandler
        {
            Respond = (_, _) => Task.FromResult(Json(Documents.Minimal())),
        };
        var failed = await brokenClient.PostAsync("/api/sources/opencode/collect", null);
        Assert.Equal(HttpStatusCode.InternalServerError, failed.StatusCode);
        Assert.Equal(1, throwing.Adds);

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/sources/opencode/snapshots/latest");
        request.Headers.Add("Origin", "http://localhost:5173");
        var cors = await client.SendAsync(request);
        Assert.Equal("http://localhost:5173", cors.Headers.GetValues("Access-Control-Allow-Origin").Single());
    }

    private static HttpResponseMessage Json(string body) =>
        new(HttpStatusCode.OK) { Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json") };

    private static async Task AssertProblem(HttpResponseMessage response)
    {
        Assert.Contains("problem+json", response.Content.Headers.ContentType?.MediaType, StringComparison.Ordinal);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(string.IsNullOrWhiteSpace(body.GetProperty("requestId").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(body.GetProperty("detail").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(response.Headers.GetValues("X-Request-Id").Single()));
    }
}

public sealed class ThrowingStore(ISnapshotStore inner) : ISnapshotStore
{
    public int Adds { get; private set; }

    public void Initialize() => inner.Initialize();

    public long Add(NewSnapshot snapshot)
    {
        Adds++;
        throw new IOException("disk");
    }

    public Daily.Domain.SnapshotRecord? Get(long id) => inner.Get(id);

    public Daily.Domain.SnapshotRecord? GetLatest() => inner.GetLatest();

    public IReadOnlyList<SnapshotSummary> List(int limit) => inner.List(limit);
}

public sealed class ThrowingFactory : WebApplicationFactory<Program>
{
    private readonly ISnapshotStore _store;

    public ThrowingFactory(ISnapshotStore store)
    {
        _store = store;
        var directory = Directory.CreateTempSubdirectory("daily-throw").FullName;
        DbPath = Path.Combine(directory, "t.db");
    }

    public string DbPath { get; }

    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
    {
        builder.UseSetting("SQLITE_PATH", DbPath);
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<ISnapshotStore>();
            services.AddSingleton(_store);
        });
    }
}
