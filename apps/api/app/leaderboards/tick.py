from __future__ import annotations

import logging
from collections.abc import Sequence
from datetime import datetime, timedelta

from .models import LeaderboardSource
from .runner import IngestionRunner
from .store_protocol import SnapshotStore

log = logging.getLogger(__name__)
RETENTION = timedelta(days=30)
# Snapshot ghi giờ muộn hơn giờ cron (vài giây, và cả vài phút khi các nguồn xếp trước chạy chậm), nên nguồn
# "đến hạn" khi còn thiếu không quá khoảng này. Cron 12h nên 30 phút không ảnh hưởng độ tươi của dữ liệu.
DUE_SLACK = timedelta(minutes=30)


async def run_due(
    sources: Sequence[LeaderboardSource],
    runner: IngestionRunner,
    store: SnapshotStore,
    now: datetime,
    slack: timedelta = DUE_SLACK,
) -> list[str]:
    """Chạy các nguồn đã đến hạn theo `interval` rồi dọn snapshot quá hạn lưu. Trả id các nguồn đã chạy."""
    ran: list[str] = []
    for source in sources:
        last = await store.last_fetch(source.id)
        if last is None or now - last >= source.interval - slack:
            try:
                await runner.run(source)
            except Exception:
                # Lỗi lưu trữ của một nguồn không được làm các nguồn còn lại và prune ngừng chạy cho tới cron kế (12h).
                log.exception("Chạy nguồn %s thất bại ở khâu lưu trữ", source.id)
                continue
            ran.append(source.id)
    await store.prune(now - RETENTION)
    return ran
