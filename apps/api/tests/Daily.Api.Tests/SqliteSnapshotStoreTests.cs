using Daily.Application;
using Daily.Infrastructure;
using Microsoft.Data.Sqlite;

namespace Daily.Api.Tests;

public sealed class SqliteSnapshotStoreTests
{
    [Fact]
    public void Store_seeds_once_and_lists_newest_first()
    {
        var path = Path.Combine(Directory.CreateTempSubdirectory("daily-db").FullName, "nested", "t.db");
        var store = new SqliteSnapshotStore(path);
        store.Initialize();
        store.Initialize();
        Assert.Equal(1, Count(path, "SELECT COUNT(*) FROM sources"));

        var older = store.Add(new NewSnapshot("2026-12-15T05:00:00.000Z", "u1", "older", "{\"a\":1}"));
        var newer = store.Add(new NewSnapshot("2026-12-15T06:00:00.000Z", "u2", "newer", "{\"a\":2}"));
        var latest = store.GetLatest();
        Assert.Equal(newer, latest!.Id);
        Assert.Equal("{\"a\":2}", latest.Payload);
        Assert.Null(store.Get(older + 100));
        var listed = store.List(1);
        Assert.Single(listed);
        Assert.Equal(newer, listed[0].Id);
        Assert.Equal("newer", listed[0].Summary);
        Assert.Equal(older, store.Get(older)!.Id);
        Assert.Equal(Directory.GetCurrentDirectory(), SqliteSnapshotStore.DirectoryFor("/"));
        Assert.EndsWith("nested", SqliteSnapshotStore.DirectoryFor(path).TrimEnd(Path.DirectorySeparatorChar), StringComparison.Ordinal);
    }

    private static long Count(string path, string sql)
    {
        using var connection = new SqliteConnection($"Data Source={path}");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        return (long)(command.ExecuteScalar() ?? 0L);
    }
}
