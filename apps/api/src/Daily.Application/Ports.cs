using Daily.Domain;

namespace Daily.Application;

public interface IOpenCodeClient
{
    Task<string> GetRawAsync(CancellationToken cancellationToken);
}

public interface ICollectGate
{
    Task<IAsyncDisposable?> TryEnterAsync(CancellationToken cancellationToken);
}

public sealed record NewSnapshot(
    string CollectedAt,
    string UpstreamUpdatedAt,
    string Summary,
    string Payload);

public sealed record SnapshotSummary(
    long Id,
    string CollectedAt,
    string UpstreamUpdatedAt,
    string Summary);

public interface ISnapshotStore
{
    void Initialize();

    long Add(NewSnapshot snapshot);

    SnapshotRecord? Get(long id);

    SnapshotRecord? GetLatest();

    IReadOnlyList<SnapshotSummary> List(int limit);
}
