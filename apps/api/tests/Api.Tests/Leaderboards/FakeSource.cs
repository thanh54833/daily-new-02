using Api.Features.Leaderboards;

namespace Api.Tests.Leaderboards;

public sealed class FakeSource(string id = "fake", int intervalMinutes = 60) : ILeaderboardSource
{
    public string Id => id;
    public string DisplayName => "Fake " + id;
    public TimeSpan Interval => TimeSpan.FromMinutes(intervalMinutes);
    public IReadOnlyList<BoardInfo> Boards { get; set; } = [new($"{id}/main", "Main board")];
    public Func<CancellationToken, Task<IReadOnlyList<BoardResult>>> OnFetch { get; set; } =
        _ => Task.FromResult<IReadOnlyList<BoardResult>>([new("fake/main", [new BoardEntry(1, "a", 1, "tokens", new Dictionary<string, string>())])]);
    public int Calls { get; private set; }

    public Task<IReadOnlyList<BoardResult>> FetchAsync(CancellationToken ct)
    {
        Calls++;
        return OnFetch(ct);
    }
}
