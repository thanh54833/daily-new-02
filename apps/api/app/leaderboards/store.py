from __future__ import annotations

import json
import sqlite3
import threading
from datetime import UTC, datetime, timedelta
from pathlib import Path

from .models import BoardEntry, SnapshotStatus, StoredSnapshot

MAX_ERROR_LENGTH = 500

MIGRATION = Path(__file__).resolve().parents[2] / "migrations" / "0001_init.sql"


def _to_ms(dt: datetime) -> int:
    return int(dt.timestamp() * 1000)


def _from_ms(ms: int) -> datetime:
    return datetime.fromtimestamp(ms / 1000, tz=UTC)


class SqliteSnapshotStore:
    """SnapshotStore trên SQLite (dev cục bộ và test). Các method async nhưng gọi sqlite3 đồng bộ."""

    def __init__(self, path: str = ":memory:") -> None:
        if path != ":memory:":
            Path(path).parent.mkdir(parents=True, exist_ok=True)
        self._db = sqlite3.connect(path, check_same_thread=False)
        self._db.execute("PRAGMA foreign_keys = ON")
        self._lock = threading.Lock()
        with self._lock:
            self._db.executescript(MIGRATION.read_text(encoding="utf-8"))

    async def close(self) -> None:
        with self._lock:
            self._db.close()

    async def save_ok(self, source_id: str, board_key: str, at: datetime, entries: list[BoardEntry]) -> None:
        with self._lock, self._db:
            cur = self._db.execute(
                "INSERT INTO snapshots(source_id, board_key, fetched_at, status) VALUES (?,?,?,?)",
                (source_id, board_key, _to_ms(at), SnapshotStatus.OK),
            )
            self._db.executemany(
                "INSERT INTO entries(snapshot_id, rank, name, value, unit, extra_json) VALUES (?,?,?,?,?,?)",
                [(cur.lastrowid, e.rank, e.name, e.value, e.unit, json.dumps(e.extra, ensure_ascii=False)) for e in entries],
            )

    async def save_error(self, source_id: str, board_key: str, at: datetime, error: str) -> None:
        with self._lock, self._db:
            self._db.execute(
                "INSERT INTO snapshots(source_id, board_key, fetched_at, status, error) VALUES (?,?,?,?,?)",
                (source_id, board_key, _to_ms(at), SnapshotStatus.ERROR, error[:MAX_ERROR_LENGTH]),
            )

    async def latest(self, board_key: str, status: SnapshotStatus, entry_limit: int | None = None) -> StoredSnapshot | None:
        with self._lock:
            row = self._db.execute(
                "SELECT id, source_id, board_key, fetched_at, status, error FROM snapshots "
                "WHERE board_key=? AND status=? ORDER BY fetched_at DESC, id DESC LIMIT 1",
                (board_key, status),
            ).fetchone()
            if row is None:
                return None
            entries = (
                self._db.execute(
                    "SELECT rank, name, value, unit, extra_json FROM entries WHERE snapshot_id=? ORDER BY rank, id LIMIT ?",
                    (row[0], -1 if entry_limit is None else entry_limit),
                ).fetchall()
                if status == SnapshotStatus.OK
                else []
            )
        return StoredSnapshot(
            id=row[0],
            source_id=row[1],
            board_key=row[2],
            fetched_at=_from_ms(row[3]),
            status=SnapshotStatus(row[4]),
            error=row[5],
            entries=[BoardEntry(r[0], r[1], r[2], r[3], json.loads(r[4])) for r in entries],
        )

    async def last_fetch(self, source_id: str) -> datetime | None:
        with self._lock:
            row = self._db.execute("SELECT MAX(fetched_at) FROM snapshots WHERE source_id=?", (source_id,)).fetchone()
        return None if row[0] is None else _from_ms(row[0])

    async def prune(self, older_than: datetime) -> int:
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

    async def try_lease(self, source_id: str, now: datetime, ttl: timedelta) -> bool:
        with self._lock, self._db:
            cur = self._db.execute(
                "INSERT INTO leases(source_id, locked_until) VALUES (?,?) "
                "ON CONFLICT(source_id) DO UPDATE SET locked_until=excluded.locked_until WHERE leases.locked_until <= ?",
                (source_id, _to_ms(now + ttl), _to_ms(now)),
            )
            return cur.rowcount == 1

    async def release_lease(self, source_id: str) -> None:
        with self._lock, self._db:
            self._db.execute("DELETE FROM leases WHERE source_id=?", (source_id,))

    async def try_cooldown(self, source_id: str, now: datetime, window: timedelta) -> timedelta | None:
        with self._lock, self._db:
            cur = self._db.execute(
                "INSERT INTO cooldowns(source_id, last_at) VALUES (?,?) "
                "ON CONFLICT(source_id) DO UPDATE SET last_at=excluded.last_at WHERE cooldowns.last_at <= ?",
                (source_id, _to_ms(now), _to_ms(now - window)),
            )
            if cur.rowcount == 1:
                return None
            last = self._db.execute("SELECT last_at FROM cooldowns WHERE source_id=?", (source_id,)).fetchone()[0]
        return window - (now - _from_ms(last))
