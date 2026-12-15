namespace Daily.Application;

public sealed class CollectOpenCode(IOpenCodeClient client, ISnapshotStore store, ICollectGate gate, TimeProvider time)
{
    public async Task<CollectAcknowledgement> ExecuteAsync(CancellationToken cancellationToken)
    {
        var lease = await gate.TryEnterAsync(cancellationToken).ConfigureAwait(false);
        if (lease is null)
        {
            throw new CollectBusyException();
        }

        try
        {
            var raw = await client.GetRawAsync(cancellationToken).ConfigureAwait(false);
            var validated = OpenCodeValidator.Validate(raw);
            var collectedAt = UtcFormat.Format(time.GetUtcNow());
            var id = store.Add(new NewSnapshot(collectedAt, validated.UpstreamUpdatedAt, validated.Summary, raw));
            return new CollectAcknowledgement(id, collectedAt, validated.UpstreamUpdatedAt, validated.Summary);
        }
        finally
        {
            await lease.DisposeAsync().ConfigureAwait(false);
        }
    }
}

public sealed class SnapshotQueries(ISnapshotStore store)
{
    public SnapshotDetail? Latest()
    {
        var row = store.GetLatest();
        return row is null ? null : OpenCodeMapper.Map(row);
    }

    public SnapshotDetail GetRequired(long id)
    {
        var row = store.Get(id) ?? throw new SnapshotNotFoundException();
        return OpenCodeMapper.Map(row);
    }

    public IReadOnlyList<SnapshotSummary> List(int limit) => store.List(limit);
}
