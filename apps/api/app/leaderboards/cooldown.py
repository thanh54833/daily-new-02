from __future__ import annotations

from collections.abc import Callable
from datetime import datetime, timedelta

WINDOW = timedelta(minutes=1)


class RefreshCooldown:
    """Giới hạn refresh tay: tối thiểu 1 phút giữa hai lần cho cùng một nguồn."""

    def __init__(self, clock: Callable[[], datetime]) -> None:
        self._clock = clock
        self._last: dict[str, datetime] = {}

    def try_acquire(self, source_id: str) -> timedelta | None:
        """None nếu được phép (và ghi nhận); ngược lại trả thời gian còn phải chờ."""
        now = self._clock()
        prev = self._last.get(source_id)
        if prev is not None and now - prev < WINDOW:
            return WINDOW - (now - prev)
        self._last[source_id] = now
        return None
