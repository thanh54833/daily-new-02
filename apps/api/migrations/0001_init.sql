CREATE TABLE IF NOT EXISTS snapshots (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    source_id TEXT NOT NULL,
    board_key TEXT NOT NULL,
    fetched_at INTEGER NOT NULL,  -- epoch mili giây UTC, để sắp xếp được
    status INTEGER NOT NULL,
    error TEXT
);
CREATE TABLE IF NOT EXISTS entries (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    snapshot_id INTEGER NOT NULL REFERENCES snapshots(id) ON DELETE CASCADE,
    rank INTEGER NOT NULL,
    name TEXT NOT NULL,
    value REAL,
    unit TEXT NOT NULL,
    extra_json TEXT NOT NULL
);
CREATE TABLE IF NOT EXISTS leases (
    source_id TEXT PRIMARY KEY,
    locked_until INTEGER NOT NULL  -- epoch mili giây UTC; hết hạn thì lấy lại được
);
CREATE TABLE IF NOT EXISTS cooldowns (
    source_id TEXT PRIMARY KEY,
    last_at INTEGER NOT NULL
);
CREATE INDEX IF NOT EXISTS ix_snapshots_board ON snapshots(board_key, status, fetched_at);
CREATE INDEX IF NOT EXISTS ix_snapshots_source ON snapshots(source_id, fetched_at);
CREATE INDEX IF NOT EXISTS ix_entries_snapshot ON entries(snapshot_id);
