namespace Api.Features.Leaderboards;

/// <summary>Key dạng "sourceId/boardId".</summary>
public sealed record BoardInfo(string Key, string Title);

public sealed record BoardResult(string BoardKey, IReadOnlyList<BoardEntry> Entries);

public sealed class SourceParseException : Exception
{
    public SourceParseException(string message) : base(message) { }
    public SourceParseException() { }
    public SourceParseException(string message, Exception inner) : base(message, inner) { }
}

public interface ILeaderboardSource
{
    string Id { get; }
    string DisplayName { get; }
    TimeSpan Interval { get; }
    IReadOnlyList<BoardInfo> Boards { get; }
    Task<IReadOnlyList<BoardResult>> FetchAsync(CancellationToken ct);
}
