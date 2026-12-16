namespace Api.Features.Leaderboards;

public sealed record EntryDto(int Rank, string Name, double? Value, string Unit, IReadOnlyDictionary<string, string> Extra);

/// <param name="State">"empty" | "ok" | "stale" | "error"</param>
public sealed record BoardCard(
    string Key,
    string SourceId,
    string SourceName,
    string Title,
    string State,
    DateTimeOffset? FetchedAt,
    string? Error,
    IReadOnlyList<EntryDto> Entries);

public sealed record RefreshResponse(IReadOnlyList<BoardCard> Boards);
