using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace Api.Features.Leaderboards;

public sealed class SnapshotStore(IDbContextFactory<LeaderboardDb> dbFactory)
{
    private const int MaxErrorLength = 500;

    public async Task SaveOkAsync(string sourceId, string boardKey, DateTimeOffset at, IReadOnlyList<BoardEntry> entries, CancellationToken ct)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var row = new SnapshotRow { SourceId = sourceId, BoardKey = boardKey, FetchedAt = at, Status = SnapshotStatus.Ok };
        row.Entries.AddRange(entries.Select(e => new EntryRow
        {
            Rank = e.Rank,
            Name = e.Name,
            Value = e.Value,
            Unit = e.Unit,
            ExtraJson = JsonSerializer.Serialize(e.Extra),
        }));
        db.Snapshots.Add(row);
        await db.SaveChangesAsync(ct);
    }

    public async Task SaveErrorAsync(string sourceId, string boardKey, DateTimeOffset at, string error, CancellationToken ct)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var trimmed = error.Length > MaxErrorLength ? error[..MaxErrorLength] : error;
        db.Snapshots.Add(new SnapshotRow
        {
            SourceId = sourceId,
            BoardKey = boardKey,
            FetchedAt = at,
            Status = SnapshotStatus.Error,
            Error = trimmed,
        });
        await db.SaveChangesAsync(ct);
    }

    public async Task<StoredSnapshot?> LatestAsync(string boardKey, SnapshotStatus status, CancellationToken ct)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var row = await db.Snapshots.AsNoTracking()
            .Include(s => s.Entries)
            .Where(s => s.BoardKey == boardKey && s.Status == status)
            .OrderByDescending(s => s.FetchedAt)
            .FirstOrDefaultAsync(ct);
        return row is null ? null : ToStored(row);
    }

    public async Task<DateTimeOffset?> LastFetchAsync(string sourceId, CancellationToken ct)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var last = await db.Snapshots.Where(s => s.SourceId == sourceId)
            .OrderByDescending(s => s.FetchedAt)
            .Select(s => (DateTimeOffset?)s.FetchedAt)
            .FirstOrDefaultAsync(ct);
        return last;
    }

    public async Task<int> PruneAsync(DateTimeOffset olderThan, CancellationToken ct)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        // Snapshot thành công mới nhất của mỗi board luôn được giữ để thẻ còn dữ liệu cũ khi nguồn hỏng lâu.
        var keep = await db.Snapshots.Where(s => s.Status == SnapshotStatus.Ok)
            .GroupBy(s => s.BoardKey)
            .Select(g => g.OrderByDescending(s => s.FetchedAt).Select(s => s.Id).First())
            .ToListAsync(ct);
        var ids = await db.Snapshots.Where(s => s.FetchedAt < olderThan && !keep.Contains(s.Id))
            .Select(s => s.Id).ToListAsync(ct);
        if (ids.Count == 0)
        {
            return 0;
        }

        await db.Entries.Where(e => ids.Contains(e.SnapshotId)).ExecuteDeleteAsync(ct);
        return await db.Snapshots.Where(s => ids.Contains(s.Id)).ExecuteDeleteAsync(ct);
    }

    private static StoredSnapshot ToStored(SnapshotRow r) => new(
        r.Id,
        r.SourceId,
        r.BoardKey,
        r.FetchedAt,
        r.Status,
        r.Error,
        r.Entries.OrderBy(e => e.Rank).Select(e => new BoardEntry(
            e.Rank,
            e.Name,
            e.Value,
            e.Unit,
            JsonSerializer.Deserialize<Dictionary<string, string>>(e.ExtraJson) ?? [])).ToList());
}
