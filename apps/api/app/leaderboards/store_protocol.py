from __future__ import annotations

from datetime import datetime, timedelta
from typing import Protocol

from .models import BoardEntry, SnapshotStatus, StoredSnapshot


class SnapshotStore(Protocol):
    """Lưu snapshot. Snapshot không bị ghi đè; lỗi cũng là một snapshot. Cài đặt: SQLite (test/dev), D1 (Worker)."""

    async def save_ok(self, source_id: str, board_key: str, at: datetime, entries: list[BoardEntry]) -> None: ...

    async def save_error(self, source_id: str, board_key: str, at: datetime, error: str) -> None: ...

    async def latest(self, board_key: str, status: SnapshotStatus, entry_limit: int | None = None) -> StoredSnapshot | None:
        """Snapshot mới nhất của board theo trạng thái; `entry_limit` chỉ lấy N dòng đầu theo rank. Snapshot lỗi không có dòng."""
        ...

    async def last_fetch(self, source_id: str) -> datetime | None: ...

    async def prune(self, older_than: datetime) -> int:
        """Xoá snapshot cũ hơn mốc, trừ snapshot ok mới nhất của mỗi board."""
        ...

    async def try_lease(self, source_id: str, now: datetime, ttl: timedelta) -> bool:
        """Giành quyền chạy một nguồn; False nếu đang có lease còn hạn. Lease hết hạn thì lấy lại được."""
        ...

    async def release_lease(self, source_id: str) -> None: ...

    async def try_cooldown(self, source_id: str, now: datetime, window: timedelta) -> timedelta | None:
        """None nếu được phép (và ghi nhận); ngược lại thời gian còn phải chờ."""
        ...

    async def close(self) -> None: ...
