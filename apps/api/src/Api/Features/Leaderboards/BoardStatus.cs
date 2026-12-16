namespace Api.Features.Leaderboards;

public enum BoardState { Empty, Ok, Stale, Error }

public static class BoardStatus
{
    public static BoardState Compute(StoredSnapshot? lastOk, StoredSnapshot? lastError, TimeSpan interval, DateTimeOffset now)
    {
        if (lastOk is null && lastError is null)
        {
            return BoardState.Empty;
        }

        if (lastError is not null && (lastOk is null || lastError.FetchedAt > lastOk.FetchedAt))
        {
            return BoardState.Error;
        }

        return now - lastOk!.FetchedAt > 2 * interval ? BoardState.Stale : BoardState.Ok;
    }
}
