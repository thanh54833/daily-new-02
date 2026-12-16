from __future__ import annotations

import json
import sqlite3
import threading
from datetime import UTC, datetime
from pathlib import Path

from .models import BoardEntry, SnapshotStatus, StoredSnapshot

MAX_ERROR_LENGTH = 500

_SCHEMA = """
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
CREATE INDEX IF NOT EXISTS ix_snapshots_board ON snapshots(board_key, status, fetched_at);
CREATE INDEX IF NOT EXISTS ix_snapshots_source ON snapshots(source_id, fetched_at);
CREATE INDEX IF NOT EXISTS ix_entries_snapshot ON entries(snapshot_id);
"""


def _to_ms(dt: datetime) -> int:
    return int(dt.timestamp() * 1000)


def _from_ms(ms: int) -> datetime:
    return datetime.fromtimestamp(ms / 1000, tz=UTC)


class SnapshotStore:
    """Lưu snapshot trong SQLite. Snapshot không bị ghi đè; lỗi cũng là một snapshot."""

    def __init__(self, path: str = ":memory:") -> None:
        if path != ":memory:":
            Path(path).parent.mkdir(parents=True, exist_ok=True)
        self._db = sqlite3.connect(path, check_same_thread=False)
        self._db.execute("PRAGMA foreign_keys = ON")
        self._lock = threading.Lock()
        with self._lock:
            self._db.executescript(_SCHEMA)

    def close(self) -> None:
        with self._lock:
            self._db.close()

    def save_ok(self, source_id: str, board_key: str, at: datetime, entries: list[BoardEntry]) -> None:
        with self._lock, self._db:
            cur = self._db.execute(
                "INSERT INTO snapshots(source_id, board_key, fetched_at, status) VALUES (?,?,?,?)",
                (source_id, board_key, _to_ms(at), SnapshotStatus.OK),
            )
            self._db.executemany(
                "INSERT INTO entries(snapshot_id, rank, name, value, unit, extra_json) VALUES (?,?,?,?,?,?)",
                [(cur.lastrowid, e.rank, e.name, e.value, e.unit, json.dumps(e.extra, ensure_ascii=False)) for e in entries],
            )

    def save_error(self, source_id: str, board_key: str, at: datetime, error: str) -> None:
        with self._lock, self._db:
            self._db.execute(
                "INSERT INTO snapshots(source_id, board_key, fetched_at, status, error) VALUES (?,?,?,?,?)",
                (source_id, board_key, _to_ms(at), SnapshotStatus.ERROR, error[:MAX_ERROR_LENGTH]),
            )

    def latest(self, board_key: str, status: SnapshotStatus) -> StoredSnapshot | None:
        with self._lock:
            row = self._db.execute(
                "SELECT id, source_id, board_key, fetched_at, status, error FROM snapshots "
                "WHERE board_key=? AND status=? ORDER BY fetched_at DESC, id DESC LIMIT 1",
                (board_key, status),
            ).fetchone()
            if row is None:
                return None
            entries = self._db.execute(
                "SELECT rank, name, value, unit, extra_json FROM entries WHERE snapshot_id=? ORDER BY rank, id",
                (row[0],),
            ).fetchall()
        return StoredSnapshot(
            id=row[0],
            source_id=row[1],
            board_key=row[2],
            fetched_at=_from_ms(row[3]),
            status=SnapshotStatus(row[4]),
            error=row[5],
            entries=[BoardEntry(r[0], r[1], r[2], r[3], json.loads(r[4])) for r in entries],
        )

    def last_fetch(self, source_id: str) -> datetime | None:
        with self._lock:
            row = self._db.execute("SELECT MAX(fetched_at) FROM snapshots WHERE source_id=?", (source_id,)).fetchone()
        return None if row[0] is None else _from_ms(row[0])

    def prune(self, older_than: datetime) -> int:
        """Xoá snapshot cũ hơn mốc, trừ snapshot ok mới nhất của mỗi board (để thẻ còn dữ liệu khi nguồn hỏng lâu)."""
        with self._lock, self._db:
            cur = self._db.execute(
                "DELETE FROM snapshots WHERE fetched_at < ? AND id NOT IN ("
                "  SELECT id FROM snapshots s WHERE status=? AND id = ("
                "    SELECT id FROM snapshots WHERE board_key=s.board_key AND status=? "
                "    ORDER BY fetched_at DESC, id DESC LIMIT 1))",
                (_to_ms(older_than), SnapshotStatus.OK, SnapshotStatus.OK),
            )
            return cur.rowcount
