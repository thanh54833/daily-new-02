using Microsoft.Data.Sqlite;

namespace Daily.Infrastructure;

public sealed class SqliteSnapshotStore(string path) : Daily.Application.ISnapshotStore
{
    private const string Schema = """
        CREATE TABLE IF NOT EXISTS sources (
          id INTEGER PRIMARY KEY,
          key TEXT NOT NULL UNIQUE,
          display_name TEXT NOT NULL
        );

        CREATE TABLE IF NOT EXISTS snapshots (
          id INTEGER PRIMARY KEY,
          source_id INTEGER NOT NULL REFERENCES sources(id),
          collected_at TEXT NOT NULL,
          upstream_updated_at TEXT NOT NULL,
          summary TEXT NOT NULL,
          payload TEXT NOT NULL
        );

        CREATE INDEX IF NOT EXISTS ix_snapshots_source_collected
          ON snapshots (source_id, collected_at DESC);

        INSERT INTO sources (key, display_name)
        SELECT 'opencode', 'OpenCode'
        WHERE NOT EXISTS (SELECT 1 FROM sources WHERE key = 'opencode');
        """;

    public void Initialize()
    {
        Directory.CreateDirectory(DirectoryFor(path));

        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = Schema;
        command.ExecuteNonQuery();
    }

    public long Add(Daily.Application.NewSnapshot snapshot)
    {
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO snapshots (source_id, collected_at, upstream_updated_at, summary, payload)
            VALUES (
              (SELECT id FROM sources WHERE key = 'opencode'),
              $collected,
              $updated,
              $summary,
              $payload
            );
            """;
        command.Parameters.AddWithValue("$collected", snapshot.CollectedAt);
        command.Parameters.AddWithValue("$updated", snapshot.UpstreamUpdatedAt);
        command.Parameters.AddWithValue("$summary", snapshot.Summary);
        command.Parameters.AddWithValue("$payload", snapshot.Payload);
        command.ExecuteNonQuery();

        using var idCommand = connection.CreateCommand();
        idCommand.Transaction = transaction;
        idCommand.CommandText = "SELECT last_insert_rowid();";
        var id = Convert.ToInt64(idCommand.ExecuteScalar(), System.Globalization.CultureInfo.InvariantCulture);
        transaction.Commit();
        return id;
    }

    public Daily.Domain.SnapshotRecord? Get(long id)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, collected_at, upstream_updated_at, summary, payload
            FROM snapshots
            WHERE id = $id
              AND source_id = (SELECT id FROM sources WHERE key = 'opencode');
            """;
        command.Parameters.AddWithValue("$id", id);
        using var reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return new Daily.Domain.SnapshotRecord(
            reader.GetInt64(0),
            reader.GetString(1),
            reader.GetString(2),
            reader.GetString(3),
            reader.GetString(4));
    }

    public Daily.Domain.SnapshotRecord? GetLatest()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, collected_at, upstream_updated_at, summary, payload
            FROM snapshots
            WHERE source_id = (SELECT id FROM sources WHERE key = 'opencode')
            ORDER BY collected_at DESC, id DESC
            LIMIT 1;
            """;
        using var reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return new Daily.Domain.SnapshotRecord(
            reader.GetInt64(0),
            reader.GetString(1),
            reader.GetString(2),
            reader.GetString(3),
            reader.GetString(4));
    }

    public IReadOnlyList<Daily.Application.SnapshotSummary> List(int limit)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, collected_at, upstream_updated_at, summary
            FROM snapshots
            WHERE source_id = (SELECT id FROM sources WHERE key = 'opencode')
            ORDER BY collected_at DESC, id DESC
            LIMIT $limit;
            """;
        command.Parameters.AddWithValue("$limit", limit);
        using var reader = command.ExecuteReader();
        var rows = new List<Daily.Application.SnapshotSummary>();
        while (reader.Read())
        {
            rows.Add(new Daily.Application.SnapshotSummary(
                reader.GetInt64(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3)));
        }

        return rows;
    }

    public static string DirectoryFor(string databasePath) =>
        Path.GetDirectoryName(Path.GetFullPath(databasePath)) ?? Directory.GetCurrentDirectory();

    private SqliteConnection Open()
    {
        var connection = new SqliteConnection($"Data Source={path}");
        connection.Open();
        using var pragma = connection.CreateCommand();
        pragma.CommandText = "PRAGMA foreign_keys = ON;";
        pragma.ExecuteNonQuery();
        return connection;
    }
}
