namespace Daily.Domain;

public sealed record SnapshotRecord(
    long Id,
    string CollectedAt,
    string UpstreamUpdatedAt,
    string Summary,
    string Payload);
