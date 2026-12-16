using Api.Features.Leaderboards;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace Api.Tests.Leaderboards;

public class IngestionRunnerTests
{
    private static BoardEntry E(int r) => new(r, "m" + r, r, "tokens", new Dictionary<string, string>());

    private static IngestionRunner Runner(SqliteFixture f, FakeTimeProvider clock) =>
        new(f.Store, clock, NullLogger<IngestionRunner>.Instance);

    [Fact]
    public async Task Success_saves_ok_snapshot_per_board()
    {
        using var f = new SqliteFixture();
        var ct = TestContext.Current.CancellationToken;
        var src = new FakeSource
        {
            Boards = [new("fake/a", "A"), new("fake/b", "B")],
            OnFetch = _ => Task.FromResult<IReadOnlyList<BoardResult>>([new("fake/a", [E(1)]), new("fake/b", [E(1), E(2)])]),
        };
        await Runner(f, new FakeTimeProvider()).RunAsync(src, ct);

        Assert.Single((await f.Store.LatestAsync("fake/a", SnapshotStatus.Ok, ct))!.Entries);
        Assert.Equal(2, (await f.Store.LatestAsync("fake/b", SnapshotStatus.Ok, ct))!.Entries.Count);
    }

    [Fact]
    public async Task Source_throws_saves_error_for_every_declared_board_and_does_not_throw()
    {
        using var f = new SqliteFixture();
        var ct = TestContext.Current.CancellationToken;
        var src = new FakeSource
        {
            Boards = [new("fake/a", "A"), new("fake/b", "B")],
            OnFetch = _ => throw new SourceParseException("bad header"),
        };
        await Runner(f, new FakeTimeProvider()).RunAsync(src, ct);

        foreach (var key in new[] { "fake/a", "fake/b" })
        {
            var err = await f.Store.LatestAsync(key, SnapshotStatus.Error, ct);
            Assert.Equal("bad header", err!.Error);
        }
    }

    [Fact]
    public async Task Zero_entries_is_treated_as_parse_error()
    {
        using var f = new SqliteFixture();
        var ct = TestContext.Current.CancellationToken;
        var src = new FakeSource { OnFetch = _ => Task.FromResult<IReadOnlyList<BoardResult>>([new("fake/main", [])]) };
        await Runner(f, new FakeTimeProvider()).RunAsync(src, ct);

        Assert.Null(await f.Store.LatestAsync("fake/main", SnapshotStatus.Ok, ct));
        Assert.NotNull(await f.Store.LatestAsync("fake/main", SnapshotStatus.Error, ct));
    }

    [Fact]
    public async Task Board_missing_from_result_is_saved_as_error()
    {
        using var f = new SqliteFixture();
        var ct = TestContext.Current.CancellationToken;
        var src = new FakeSource
        {
            Boards = [new("fake/a", "A"), new("fake/b", "B")],
            OnFetch = _ => Task.FromResult<IReadOnlyList<BoardResult>>([new("fake/a", [E(1)])]),
        };
        await Runner(f, new FakeTimeProvider()).RunAsync(src, ct);

        Assert.NotNull(await f.Store.LatestAsync("fake/a", SnapshotStatus.Ok, ct));
        Assert.NotNull(await f.Store.LatestAsync("fake/b", SnapshotStatus.Error, ct));
    }

    [Fact]
    public async Task Concurrent_runs_of_same_source_fetch_only_once()
    {
        using var f = new SqliteFixture();
        var ct = TestContext.Current.CancellationToken;
        var gate = new TaskCompletionSource();
        var src = new FakeSource
        {
            OnFetch = async _ =>
            {
                await gate.Task;
                return [new BoardResult("fake/main", [E(1)])];
            },
        };
        var runner = Runner(f, new FakeTimeProvider());
        var first = runner.RunAsync(src, ct);
        await runner.RunAsync(src, ct); // lần hai thấy đang chạy nên bỏ qua ngay
        gate.SetResult();
        await first;
        Assert.Equal(1, src.Calls);
    }

    [Fact]
    public async Task Cancellation_propagates()
    {
        using var f = new SqliteFixture();
        using var cts = new CancellationTokenSource();
        var src = new FakeSource { OnFetch = _ => throw new OperationCanceledException() };
        await cts.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Runner(f, new FakeTimeProvider()).RunAsync(src, cts.Token));
    }
}

public class BoardStatusTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 12, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Hour = TimeSpan.FromHours(1);

    private static StoredSnapshot S(SnapshotStatus st, DateTimeOffset at) => new(1, "s", "s/b", at, st, null, []);

    [Fact]
    public void No_snapshots_is_Empty() =>
        Assert.Equal(BoardState.Empty, BoardStatus.Compute(null, null, Hour, Now));

    [Fact]
    public void Error_without_ok_is_Error() =>
        Assert.Equal(BoardState.Error, BoardStatus.Compute(null, S(SnapshotStatus.Error, Now), Hour, Now));

    [Fact]
    public void Error_newer_than_ok_is_Error() =>
        Assert.Equal(BoardState.Error, BoardStatus.Compute(S(SnapshotStatus.Ok, Now - Hour), S(SnapshotStatus.Error, Now), Hour, Now));

    [Fact]
    public void Ok_newer_than_error_is_Ok() =>
        Assert.Equal(BoardState.Ok, BoardStatus.Compute(S(SnapshotStatus.Ok, Now), S(SnapshotStatus.Error, Now - Hour), Hour, Now));

    [Fact]
    public void Exactly_two_intervals_old_is_Ok() =>
        Assert.Equal(BoardState.Ok, BoardStatus.Compute(S(SnapshotStatus.Ok, Now - 2 * Hour), null, Hour, Now));

    [Fact]
    public void More_than_two_intervals_old_is_Stale() =>
        Assert.Equal(BoardState.Stale, BoardStatus.Compute(S(SnapshotStatus.Ok, Now - 2 * Hour - TimeSpan.FromSeconds(1)), null, Hour, Now));
}
