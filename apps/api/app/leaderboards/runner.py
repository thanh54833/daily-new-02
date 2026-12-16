from __future__ import annotations

import logging
from collections.abc import Callable
from datetime import datetime, timedelta

from .models import LeaderboardSource
from .store_protocol import SnapshotStore

log = logging.getLogger(__name__)
LEASE_TTL = timedelta(minutes=5)


class IngestionRunner:
    def __init__(self, store: SnapshotStore, clock: Callable[[], datetime]) -> None:
        self._store = store
        self._clock = clock

    async def run(self, source: LeaderboardSource) -> None:
        """Lấy một nguồn và ghi snapshot; mọi lỗi (trừ huỷ) thành snapshot lỗi.
        Nguồn đang được lấy (cron hoặc refresh tay, giữ lease trong store) thì bỏ qua lần gọi này."""
        if not await self._store.try_lease(source.id, self._clock(), LEASE_TTL):
            log.info("Nguồn %s đang được lấy, bỏ qua lần gọi này", source.id)
            return
        try:
            await self._run_locked(source)
        finally:
            await self._store.release_lease(source.id)

    async def _run_locked(self, source: LeaderboardSource) -> None:
        now = self._clock()
        try:
            results = await source.fetch()
        except Exception as ex:
            log.warning("Lấy nguồn %s thất bại", source.id, exc_info=ex)
            message = str(ex) or type(ex).__name__
            for board in source.boards:
                await self._store.save_error(source.id, board.key, now, message)
            return

        by_key = {r.board_key: r for r in results}
        for board in source.boards:
            result = by_key.get(board.key)
            if result is None or not result.entries:
                msg = "Nguồn không trả bảng này" if result is None else "Nguồn trả bảng rỗng"
                log.warning("Bảng %s không hợp lệ: %s", board.key, msg)
                await self._store.save_error(source.id, board.key, now, msg)
                continue
            await self._store.save_ok(source.id, board.key, now, result.entries)
