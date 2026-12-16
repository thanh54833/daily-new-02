from __future__ import annotations

import asyncio
import contextlib
import logging
from collections.abc import Callable, Sequence
from datetime import datetime, timedelta

from .models import LeaderboardSource
from .runner import IngestionRunner
from .store_protocol import SnapshotStore

log = logging.getLogger(__name__)
RETENTION = timedelta(days=30)
TICK_EVERY = 60.0


class LeaderboardScheduler:
    def __init__(
        self,
        sources: Sequence[LeaderboardSource],
        runner: IngestionRunner,
        store: SnapshotStore,
        clock: Callable[[], datetime],
    ) -> None:
        self._sources = sources
        self._runner = runner
        self._store = store
        self._clock = clock
        self._task: asyncio.Task[None] | None = None

    def start(self) -> None:
        self._task = asyncio.create_task(self._loop(), name="leaderboard-scheduler")

    async def stop(self) -> None:
        if self._task is not None:
            self._task.cancel()
            with contextlib.suppress(asyncio.CancelledError):
                await self._task

    async def _loop(self) -> None:
        while True:
            try:
                await self.tick()
            except Exception:
                log.exception("Vòng lấy dữ liệu bảng xếp hạng thất bại")
            await asyncio.sleep(TICK_EVERY)

    async def tick(self) -> None:
        """Một vòng: lấy các nguồn đã đến hạn rồi dọn snapshot quá hạn lưu."""
        for source in self._sources:
            last = await self._store.last_fetch(source.id)
            if last is None or self._clock() - last >= source.interval:
                await self._runner.run(source)
        await self._store.prune(self._clock() - RETENTION)
