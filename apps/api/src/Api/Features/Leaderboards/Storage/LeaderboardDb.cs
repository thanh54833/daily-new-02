using Microsoft.EntityFrameworkCore;

namespace Api.Features.Leaderboards;

public sealed class SnapshotRow
{
    public long Id { get; set; }
    public required string SourceId { get; set; }
    public required string BoardKey { get; set; }
    public DateTimeOffset FetchedAt { get; set; }
    public SnapshotStatus Status { get; set; }
    public string? Error { get; set; }
    public List<EntryRow> Entries { get; set; } = [];
}

public sealed class EntryRow
{
    public long Id { get; set; }
    public long SnapshotId { get; set; }
    public int Rank { get; set; }
    public required string Name { get; set; }
    public double? Value { get; set; }
    public required string Unit { get; set; }
    public required string ExtraJson { get; set; }
}

public sealed class LeaderboardDb(DbContextOptions<LeaderboardDb> options) : DbContext(options)
{
    public DbSet<SnapshotRow> Snapshots => Set<SnapshotRow>();
    public DbSet<EntryRow> Entries => Set<EntryRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<SnapshotRow>(e =>
        {
            e.HasIndex(x => new { x.BoardKey, x.Status, x.FetchedAt });
            e.HasIndex(x => new { x.SourceId, x.FetchedAt });
            e.HasMany(x => x.Entries).WithOne().HasForeignKey(x => x.SnapshotId).OnDelete(DeleteBehavior.Cascade);
            // SQLite không sắp xếp được DateTimeOffset: lưu dạng ticks UTC.
            e.Property(x => x.FetchedAt).HasConversion(v => v.UtcTicks, v => new DateTimeOffset(v, TimeSpan.Zero));
        });
    }
}
