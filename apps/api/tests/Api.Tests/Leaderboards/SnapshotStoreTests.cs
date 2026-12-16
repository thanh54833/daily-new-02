using Api.Features.Leaderboards;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Api.Tests.Leaderboards;

public sealed class SqliteFixture : IDisposable
{
    private readonly SqliteConnection _conn = new("Data Source=:memory:");

    public SqliteFixture()
    {
        _conn.Open();
        Factory = new TestDbFactory(_conn);
        using var db = Factory.CreateDbContext();
        db.Database.EnsureCreated();
    }

    public IDbContextFactory<LeaderboardDb> Factory { get; }

    public SnapshotStore Store => new(Factory);

    public void Dispose() => _conn.Dispose();

    private sealed class TestDbFactory(SqliteConnection conn) : IDbContextFactory<LeaderboardDb>
    {
        public LeaderboardDb CreateDbContext() =>
            new(new DbContextOptionsBuilder<LeaderboardDb>().UseSqlite(conn).Options);
    }
}

public class SnapshotStoreTests
{
    private static readonly DateTimeOffset T1 = new(2026, 12, 16, 1, 0, 0, TimeSpan.Zero);
    private static BoardEntry E(int rank, string name) =>
        new(rank, name, rank * 10.0, "tokens", new Dictionary<string, string> { ["lab"] = "x" });

    [Fact]
    public async Task SaveOk_then_Latest_returns_entries_with_extra()
    {
        using var f = new SqliteFixture();
        var ct = TestContext.Current.CancellationToken;
        await f.Store.SaveOkAsync("s", "s/b", T1, [E(1, "a"), E(2, "b")], ct);

        var snap = await f.Store.LatestAsync("s/b", SnapshotStatus.Ok, ct);

        Assert.NotNull(snap);
        Assert.Equal(["a", "b"], snap.Entries.Select(e => e.Name));
        Assert.Equal("x", snap.Entries[0].Extra["lab"]);
        Assert.Equal(T1, snap.FetchedAt);
    }

    [Fact]
    public async Task Latest_Ok_ignores_newer_Error_snapshot()
    {
        using var f = new SqliteFixture();
        var ct = TestContext.Current.CancellationToken;
        await f.Store.SaveOkAsync("s", "s/b", T1, [E(1, "a")], ct);
        await f.Store.SaveErrorAsync("s", "s/b", T1.AddHours(1), "boom", ct);

        var ok = await f.Store.LatestAsync("s/b", SnapshotStatus.Ok, ct);
        var err = await f.Store.LatestAsync("s/b", SnapshotStatus.Error, ct);

        Assert.Equal(T1, ok!.FetchedAt);
        Assert.Equal(T1.AddHours(1), err!.FetchedAt);
        Assert.Equal("boom", err.Error);
    }

    [Fact]
    public async Task LastFetch_considers_any_status()
    {
        using var f = new SqliteFixture();
        var ct = TestContext.Current.CancellationToken;
        Assert.Null(await f.Store.LastFetchAsync("s", ct));
        await f.Store.SaveOkAsync("s", "s/b", T1, [E(1, "a")], ct);
        await f.Store.SaveErrorAsync("s", "s/b", T1.AddHours(2), "x", ct);
        Assert.Equal(T1.AddHours(2), await f.Store.LastFetchAsync("s", ct));
    }

    [Fact]
    public async Task Prune_deletes_snapshots_and_entries_older_than_cutoff()
    {
        using var f = new SqliteFixture();
        var ct = TestContext.Current.CancellationToken;
        await f.Store.SaveOkAsync("s", "s/b", T1, [E(1, "old")], ct);
        await f.Store.SaveOkAsync("s", "s/b", T1.AddDays(40), [E(1, "new")], ct);

        var removed = await f.Store.PruneAsync(T1.AddDays(10), ct);

        Assert.Equal(1, removed);
        await using var db = f.Factory.CreateDbContext();
        Assert.Equal(1, await db.Snapshots.CountAsync(ct));
        Assert.Equal(1, await db.Entries.CountAsync(ct));
    }

    [Fact]
    public async Task Prune_keeps_newest_ok_snapshot_per_board_even_when_older_than_cutoff()
    {
        using var f = new SqliteFixture();
        var ct = TestContext.Current.CancellationToken;
        await f.Store.SaveOkAsync("s", "s/b", T1, [E(1, "ancient-1")], ct);
        await f.Store.SaveOkAsync("s", "s/b", T1.AddDays(1), [E(1, "last-good")], ct);
        await f.Store.SaveErrorAsync("s", "s/b", T1.AddDays(2), "broken", ct);

        await f.Store.PruneAsync(T1.AddDays(60), ct);

        var ok = await f.Store.LatestAsync("s/b", SnapshotStatus.Ok, ct);
        Assert.Equal("last-good", ok!.Entries[0].Name);
        Assert.Null(await f.Store.LatestAsync("s/b", SnapshotStatus.Error, ct));
    }
}
