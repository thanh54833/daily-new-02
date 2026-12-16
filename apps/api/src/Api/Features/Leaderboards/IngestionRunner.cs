using System.Collections.Concurrent;

namespace Api.Features.Leaderboards;

public sealed partial class IngestionRunner(SnapshotStore store, TimeProvider clock, ILogger<IngestionRunner> log)
{
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _locks = new();

    /// <summary>
    /// Lấy dữ liệu một nguồn và ghi snapshot; mọi lỗi (trừ huỷ) được ghi thành snapshot lỗi.
    /// Nếu nguồn đang được lấy (scheduler hoặc refresh tay), lần gọi này bỏ qua để không dồn dập.
    /// </summary>
    public async Task RunAsync(ILeaderboardSource source, CancellationToken ct)
    {
        var gate = _locks.GetOrAdd(source.Id, _ => new SemaphoreSlim(1, 1));
        if (!await gate.WaitAsync(0, ct))
        {
            LogAlreadyRunning(log, source.Id);
            return;
        }

        try
        {
            await RunLockedAsync(source, ct);
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task RunLockedAsync(ILeaderboardSource source, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        IReadOnlyList<BoardResult> results;
        try
        {
            results = await source.FetchAsync(ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            LogFetchFailed(log, source.Id, ex);
            foreach (var board in source.Boards)
            {
                await store.SaveErrorAsync(source.Id, board.Key, now, ex.Message, ct);
            }

            return;
        }

        foreach (var board in source.Boards)
        {
            var result = results.FirstOrDefault(r => r.BoardKey == board.Key);
            if (result is null || result.Entries.Count == 0)
            {
                var msg = result is null ? "Nguồn không trả bảng này" : "Nguồn trả bảng rỗng";
                LogBoardInvalid(log, board.Key, msg);
                await store.SaveErrorAsync(source.Id, board.Key, now, msg, ct);
                continue;
            }

            await store.SaveOkAsync(source.Id, board.Key, now, result.Entries, ct);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Nguồn {SourceId} đang được lấy, bỏ qua lần gọi này")]
    private static partial void LogAlreadyRunning(ILogger logger, string sourceId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Lấy nguồn {SourceId} thất bại")]
    private static partial void LogFetchFailed(ILogger logger, string sourceId, Exception ex);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Bảng {BoardKey} không hợp lệ: {Reason}")]
    private static partial void LogBoardInvalid(ILogger logger, string boardKey, string reason);
}
