namespace Api.Features.Leaderboards;

public sealed record BoardEntry(int Rank, string Name, double? Value, string Unit, IReadOnlyDictionary<string, string> Extra);

public enum SnapshotStatus { Ok = 0, Error = 1 }

public sealed record StoredSnapshot(
    long Id,
    string SourceId,
    string BoardKey,
    DateTimeOffset FetchedAt,
    SnapshotStatus Status,
    string? Error,
    IReadOnlyList<BoardEntry> Entries);
