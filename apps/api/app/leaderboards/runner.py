from __future__ import annotations

import asyncio
import logging
from collections.abc import Callable
from datetime import datetime

from .models import LeaderboardSource
from .store import SnapshotStore

log = logging.getLogger(__name__)


class IngestionRunner:
    def __init__(self, store: SnapshotStore, clock: Callable[[], datetime]) -> None:
        self._store = store
        self._clock = clock
        self._locks: dict[str, asyncio.Lock] = {}

    async def run(self, source: LeaderboardSource) -> None:
        """Lấy một nguồn và ghi snapshot; mọi lỗi (trừ huỷ) thành snapshot lỗi.
        Nguồn đang được lấy (scheduler hoặc refresh tay) thì bỏ qua lần gọi này."""
        lock = self._locks.setdefault(source.id, asyncio.Lock())
        if lock.locked():
            log.info("Nguồn %s đang được lấy, bỏ qua lần gọi này", source.id)
            return
        async with lock:
            await self._run_locked(source)

    async def _run_locked(self, source: LeaderboardSource) -> None:
        now = self._clock()
        try:
            results = await source.fetch()
        except Exception as ex:
            log.warning("Lấy nguồn %s thất bại", source.id, exc_info=ex)
            message = str(ex) or type(ex).__name__
            for board in source.boards:
                self._store.save_error(source.id, board.key, now, message)
            return

        by_key = {r.board_key: r for r in results}
        for board in source.boards:
            result = by_key.get(board.key)
            if result is None or not result.entries:
                msg = "Nguồn không trả bảng này" if result is None else "Nguồn trả bảng rỗng"
                log.warning("Bảng %s không hợp lệ: %s", board.key, msg)
                self._store.save_error(source.id, board.key, now, msg)
                continue
            self._store.save_ok(source.id, board.key, now, result.entries)
