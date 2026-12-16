from __future__ import annotations

from collections.abc import Sequence
from datetime import datetime, timedelta

from .models import LeaderboardSource
from .runner import IngestionRunner
from .store_protocol import SnapshotStore

RETENTION = timedelta(days=30)
# Snapshot ghi giờ muộn hơn giờ cron vài giây, nên nguồn "đến hạn" khi còn thiếu không quá khoảng này.
DUE_SLACK = timedelta(minutes=5)


async def run_due(
    sources: Sequence[LeaderboardSource], runner: IngestionRunner, store: SnapshotStore, now: datetime
) -> list[str]:
    """Chạy các nguồn đã đến hạn theo `interval` rồi dọn snapshot quá hạn lưu. Trả id các nguồn đã chạy."""
    ran: list[str] = []
    for source in sources:
        last = await store.last_fetch(source.id)
        if last is None or now - last >= source.interval - DUE_SLACK:
            await runner.run(source)
            ran.append(source.id)
    await store.prune(now - RETENTION)
    return ran
