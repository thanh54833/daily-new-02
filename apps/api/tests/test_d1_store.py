"""Hành vi riêng của D1SnapshotStore (giới hạn D1: giao dịch theo batch, số truy vấn mỗi lần gọi)."""

import pytest

from app.leaderboards.d1_store import D1SnapshotStore
from app.leaderboards.models import SnapshotStatus

from .fake_d1 import FakeD1
from .fakes import entry


async def test_save_ok_is_atomic_when_an_entries_insert_fails(clock):
    d1 = FakeD1()
    store = D1SnapshotStore(d1)
    d1.fail_batch_after = 3
    with pytest.raises(RuntimeError):
        await store.save_ok("s", "s/a", clock.now, [entry(i, f"M{i}", float(i)) for i in range(1, 11)])
    d1.fail_batch_after = None
    assert await store.latest("s/a", SnapshotStatus.OK) is None  # không để lại snapshot ok thiếu dòng
    assert await store.last_fetch("s") is None


async def test_latest_error_snapshot_runs_a_single_query(clock):
    d1 = FakeD1()
    store = D1SnapshotStore(d1)
    await store.save_error("s", "s/a", clock.now, "boom")
    d1.executed_sql.clear()
    await store.latest("s/a", SnapshotStatus.ERROR)
    assert len(d1.executed_sql) == 1
