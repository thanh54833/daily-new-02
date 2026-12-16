from __future__ import annotations

import json
from datetime import UTC, datetime, timedelta
from typing import Any

from .models import BoardEntry, SnapshotStatus, StoredSnapshot

MAX_ERROR_LENGTH = 500


def _to_ms(dt: datetime) -> int:
    return int(dt.timestamp() * 1000)


def _from_ms(ms: int) -> datetime:
    return datetime.fromtimestamp(ms / 1000, tz=UTC)


def _py(value: Any) -> Any:
    """Kết quả D1 trên Workers có thể là JsProxy; đổi sang đối tượng Python. Giá trị Python giữ nguyên."""
    return value.to_py() if hasattr(value, "to_py") else value


class D1SnapshotStore:
    """SnapshotStore trên binding D1 (`db` = `env.DB`). Không bind None (D1 từ chối): cột NULL ghi NULL ngay trong câu SQL."""

    def __init__(self, db: Any) -> None:
        self._db = db

    async def close(self) -> None:
        return None

    async def save_ok(self, source_id: str, board_key: str, at: datetime, entries: list[BoardEntry]) -> None:
        """Snapshot và mọi dòng ghi trong MỘT db.batch (một giao dịch): lỗi giữa chừng không để lại snapshot thiếu dòng."""
        fetched_at = _to_ms(at)
        ok = int(SnapshotStatus.OK)
        statements = [
            self._db.prepare("INSERT INTO snapshots(source_id, board_key, fetched_at, status) VALUES (?,?,?,?)").bind(
                source_id, board_key, fetched_at, ok
            )
        ]
        snapshot_id = "(SELECT MAX(id) FROM snapshots WHERE source_id=? AND board_key=? AND fetched_at=? AND status=?)"
        for e in entries:
            extra = json.dumps(e.extra, ensure_ascii=False)
            if e.value is None:
                stmt = self._db.prepare(
                    f"INSERT INTO entries(snapshot_id, rank, name, value, unit, extra_json) VALUES ({snapshot_id},?,?,NULL,?,?)"
                ).bind(source_id, board_key, fetched_at, ok, e.rank, e.name, e.unit, extra)
            else:
                stmt = self._db.prepare(
                    f"INSERT INTO entries(snapshot_id, rank, name, value, unit, extra_json) VALUES ({snapshot_id},?,?,?,?,?)"
                ).bind(source_id, board_key, fetched_at, ok, e.rank, e.name, e.value, e.unit, extra)
            statements.append(stmt)
        await self._db.batch(statements)

    async def save_error(self, source_id: str, board_key: str, at: datetime, error: str) -> None:
        await (
            self._db.prepare("INSERT INTO snapshots(source_id, board_key, fetched_at, status, error) VALUES (?,?,?,?,?)")
            .bind(source_id, board_key, _to_ms(at), int(SnapshotStatus.ERROR), error[:MAX_ERROR_LENGTH])
            .run()
        )

    async def latest(self, board_key: str, status: SnapshotStatus, entry_limit: int | None = None) -> StoredSnapshot | None:
        row = _py(
            await self._db.prepare(
                "SELECT id, source_id, board_key, fetched_at, status, error FROM snapshots "
                "WHERE board_key=? AND status=? ORDER BY fetched_at DESC, id DESC LIMIT 1"
            )
            .bind(board_key, int(status))
            .first()
        )
        if not row:
            return None
        entries = []
        if status == SnapshotStatus.OK:  # snapshot lỗi không có dòng: bỏ một truy vấn
            res = await (
                self._db.prepare(
                    "SELECT rank, name, value, unit, extra_json FROM entries WHERE snapshot_id=? ORDER BY rank, id LIMIT ?"
                )
                .bind(row["id"], -1 if entry_limit is None else entry_limit)
                .all()
            )
            entries = [_py(r) for r in res.results]
        return StoredSnapshot(
            id=row["id"],
            source_id=row["source_id"],
            board_key=row["board_key"],
            fetched_at=_from_ms(row["fetched_at"]),
            status=SnapshotStatus(row["status"]),
            error=row["error"],
            entries=[BoardEntry(r["rank"], r["name"], r["value"], r["unit"], json.loads(r["extra_json"])) for r in entries],
        )

    async def last_fetch(self, source_id: str) -> datetime | None:
        row = _py(await self._db.prepare("SELECT MAX(fetched_at) AS m FROM snapshots WHERE source_id=?").bind(source_id).first())
        return None if not row or row["m"] is None else _from_ms(row["m"])

    async def prune(self, older_than: datetime) -> int:
        res = await (
            self._db.prepare(
                "DELETE FROM snapshots WHERE fetched_at < ? AND id NOT IN ("
                "  SELECT id FROM snapshots s WHERE status=? AND id = ("
                "    SELECT id FROM snapshots WHERE board_key=s.board_key AND status=? "
                "    ORDER BY fetched_at DESC, id DESC LIMIT 1))"
            )
            .bind(_to_ms(older_than), int(SnapshotStatus.OK), int(SnapshotStatus.OK))
            .run()
        )
        return int(res.meta.changes)

    async def try_lease(self, source_id: str, now: datetime, ttl: timedelta) -> bool:
        res = await (
            self._db.prepare(
                "INSERT INTO leases(source_id, locked_until) VALUES (?,?) "
                "ON CONFLICT(source_id) DO UPDATE SET locked_until=excluded.locked_until WHERE leases.locked_until <= ?"
            )
            .bind(source_id, _to_ms(now + ttl), _to_ms(now))
            .run()
        )
        return int(res.meta.changes) == 1

    async def release_lease(self, source_id: str) -> None:
        await self._db.prepare("DELETE FROM leases WHERE source_id=?").bind(source_id).run()

    async def try_cooldown(self, source_id: str, now: datetime, window: timedelta) -> timedelta | None:
        res = await (
            self._db.prepare(
                "INSERT INTO cooldowns(source_id, last_at) VALUES (?,?) "
                "ON CONFLICT(source_id) DO UPDATE SET last_at=excluded.last_at WHERE cooldowns.last_at <= ?"
            )
            .bind(source_id, _to_ms(now), _to_ms(now - window))
            .run()
        )
        if int(res.meta.changes) == 1:
            return None
        row = _py(await self._db.prepare("SELECT last_at FROM cooldowns WHERE source_id=?").bind(source_id).first())
        return window - (now - _from_ms(row["last_at"]))
