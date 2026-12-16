namespace Api.Features.Leaderboards;

public sealed partial class LeaderboardScheduler(
    IEnumerable<ILeaderboardSource> sources,
    IngestionRunner runner,
    SnapshotStore store,
    TimeProvider clock,
    ILogger<LeaderboardScheduler> log) : BackgroundService
{
    public static readonly TimeSpan Retention = TimeSpan.FromDays(30);
    private static readonly TimeSpan TickEvery = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await TickAsync(stoppingToken);
                await Task.Delay(TickEvery, clock, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                LogTickFailed(log, ex);
                await Task.Delay(TickEvery, clock, stoppingToken);
            }
        }
    }

    /// <summary>Một vòng: lấy các nguồn đã đến hạn rồi dọn snapshot quá hạn lưu.</summary>
    public async Task TickAsync(CancellationToken ct)
    {
        foreach (var source in sources)
        {
            var last = await store.LastFetchAsync(source.Id, ct);
            if (last is null || clock.GetUtcNow() - last.Value >= source.Interval)
            {
                await runner.RunAsync(source, ct);
            }
        }

        await store.PruneAsync(clock.GetUtcNow() - Retention, ct);
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Vòng lấy dữ liệu bảng xếp hạng thất bại")]
    private static partial void LogTickFailed(ILogger logger, Exception ex);
}
