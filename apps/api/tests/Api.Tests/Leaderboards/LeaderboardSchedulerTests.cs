using Api.Features.Leaderboards;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace Api.Tests.Leaderboards;

public class LeaderboardSchedulerTests
{
    private static (LeaderboardScheduler Scheduler, SqliteFixture Db, FakeTimeProvider Clock) Make(params FakeSource[] sources)
    {
        var db = new SqliteFixture();
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 16, 0, 0, 0, TimeSpan.Zero));
        var runner = new IngestionRunner(db.Store, clock, NullLogger<IngestionRunner>.Instance);
        return (new LeaderboardScheduler(sources, runner, db.Store, clock, NullLogger<LeaderboardScheduler>.Instance), db, clock);
    }

    [Fact]
    public async Task Tick_fetches_source_with_no_snapshot()
    {
        var src = new FakeSource();
        var (sch, db, _) = Make(src);
        using var _db = db;
        await sch.TickAsync(TestContext.Current.CancellationToken);
        Assert.Equal(1, src.Calls);
    }

    [Fact]
    public async Task Tick_skips_source_fetched_within_interval()
    {
        var src = new FakeSource(intervalMinutes: 60);
        var (sch, db, clock) = Make(src);
        using var _db = db;
        var ct = TestContext.Current.CancellationToken;
        await sch.TickAsync(ct);
        clock.Advance(TimeSpan.FromMinutes(59));
        await sch.TickAsync(ct);
        Assert.Equal(1, src.Calls);
    }

    [Fact]
    public async Task Tick_fetches_again_after_interval()
    {
        var src = new FakeSource(intervalMinutes: 60);
        var (sch, db, clock) = Make(src);
        using var _db = db;
        var ct = TestContext.Current.CancellationToken;
        await sch.TickAsync(ct);
        clock.Advance(TimeSpan.FromMinutes(60));
        await sch.TickAsync(ct);
        Assert.Equal(2, src.Calls);
    }

    [Fact]
    public async Task Tick_prunes_snapshots_older_than_30_days()
    {
        var src = new FakeSource(intervalMinutes: 60);
        var (sch, db, clock) = Make(src);
        using var _db = db;
        var ct = TestContext.Current.CancellationToken;
        await sch.TickAsync(ct);
        clock.Advance(TimeSpan.FromDays(31));
        await sch.TickAsync(ct);

        await using var ctx = db.Factory.CreateDbContext();
        Assert.Equal(1, ctx.Snapshots.Count());
    }

    [Fact]
    public async Task Failing_source_does_not_stop_others()
    {
        var bad = new FakeSource("bad") { OnFetch = _ => throw new InvalidOperationException("x") };
        var good = new FakeSource("good");
        var (sch, db, _) = Make(bad, good);
        using var _db = db;
        await sch.TickAsync(TestContext.Current.CancellationToken);
        Assert.Equal(1, good.Calls);
    }
}
