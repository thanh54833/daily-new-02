namespace Api.Features.Leaderboards;

public sealed partial class IngestionRunner(SnapshotStore store, TimeProvider clock, ILogger<IngestionRunner> log)
{
    /// <summary>Lấy dữ liệu một nguồn và ghi snapshot; mọi lỗi (trừ huỷ) được ghi thành snapshot lỗi.</summary>
    public async Task RunAsync(ILeaderboardSource source, CancellationToken ct)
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

    [LoggerMessage(Level = LogLevel.Warning, Message = "Lấy nguồn {SourceId} thất bại")]
    private static partial void LogFetchFailed(ILogger logger, string sourceId, Exception ex);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Bảng {BoardKey} không hợp lệ: {Reason}")]
    private static partial void LogBoardInvalid(ILogger logger, string boardKey, string reason);
}
