from __future__ import annotations

from collections.abc import Callable
from datetime import datetime, timedelta

from .store_protocol import SnapshotStore

WINDOW = timedelta(minutes=1)


class RefreshCooldown:
    """Giới hạn refresh tay: tối thiểu 1 phút giữa hai lần cho cùng một nguồn (trạng thái lưu trong store)."""

    def __init__(self, store: SnapshotStore, clock: Callable[[], datetime]) -> None:
        self._store = store
        self._clock = clock

    async def try_acquire(self, source_id: str) -> timedelta | None:
        """None nếu được phép (và ghi nhận); ngược lại trả thời gian còn phải chờ."""
        return await self._store.try_cooldown(source_id, self._clock(), WINDOW)
