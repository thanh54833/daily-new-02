from datetime import timedelta

import pytest

from app.leaderboards.d1_store import D1SnapshotStore
from app.leaderboards.models import SnapshotStatus
from app.leaderboards.runner import IngestionRunner
from app.leaderboards.store import SqliteSnapshotStore
from app.leaderboards.tick import DUE_SLACK, RETENTION, run_due

from .fake_d1 import FakeD1
from .fakes import FakeSource, entry

HALF_DAY = timedelta(hours=12)


@pytest.fixture(params=["sqlite", "d1"])
async def tick_store(request):
    s = SqliteSnapshotStore(":memory:") if request.param == "sqlite" else D1SnapshotStore(FakeD1())
    yield s
    await s.close()


def sources():
    return [FakeSource("a", HALF_DAY, ("a/x",)), FakeSource("b", HALF_DAY, ("b/x",))]


async def test_first_tick_runs_all_sources(tick_store, clock):
    srcs = sources()
    ran = await run_due(srcs, IngestionRunner(tick_store, clock), tick_store, clock.now)
    assert ran == ["a", "b"]
    assert [s.calls for s in srcs] == [1, 1]


async def test_second_tick_within_interval_runs_none(tick_store, clock):
    srcs = sources()
    runner = IngestionRunner(tick_store, clock)
    await run_due(srcs, runner, tick_store, clock.now)
    clock.advance(hours=6)
    assert await run_due(srcs, runner, tick_store, clock.now) == []
    assert [s.calls for s in srcs] == [1, 1]


async def test_tick_just_short_of_interval_still_runs(tick_store, clock):
    """Giờ ghi snapshot muộn hơn giờ cron vài giây: lần cron kế (đúng 12h sau giờ cron) không được bỏ lỡ cả chu kỳ."""
    srcs = sources()
    runner = IngestionRunner(tick_store, clock)
    await run_due(srcs, runner, tick_store, clock.now)
    clock.advance(hours=12)
    clock.advance(seconds=-10)
    assert await run_due(srcs, runner, tick_store, clock.now) == ["a", "b"]


async def test_tick_clearly_short_of_interval_does_not_run(tick_store, clock):
    srcs = sources()
    runner = IngestionRunner(tick_store, clock)
    await run_due(srcs, runner, tick_store, clock.now)
    clock.advance(hours=12)
    clock.advance(seconds=-1)
    clock.advance(seconds=-int(DUE_SLACK.total_seconds()))
    assert await run_due(srcs, runner, tick_store, clock.now) == []


async def test_one_failing_source_does_not_stop_others(tick_store, clock):
    srcs = sources()
    srcs[0].error = RuntimeError("down")
    ran = await run_due(srcs, IngestionRunner(tick_store, clock), tick_store, clock.now)
    assert ran == ["a", "b"]
    assert (await tick_store.latest("a/x", SnapshotStatus.ERROR)).error == "down"
    assert await tick_store.latest("b/x", SnapshotStatus.OK) is not None


async def test_tick_prunes_old_snapshots(tick_store, clock):
    await tick_store.save_ok("a", "a/x", clock.now - timedelta(days=40), [entry()])
    await tick_store.save_error("a", "a/x", clock.now - timedelta(days=39), "old")
    await run_due(sources(), IngestionRunner(tick_store, clock), tick_store, clock.now)
    assert await tick_store.latest("a/x", SnapshotStatus.ERROR) is None
    assert timedelta(days=30) == RETENTION


async def test_tick_runs_source_whose_last_fetch_drifted_by_slow_earlier_sources(tick_store, clock):
    """Nguồn xếp sau có giờ ghi muộn hơn giờ cron cả vài phút (các nguồn trước chạy chậm): vẫn phải chạy ở cron kế."""
    srcs = sources()
    runner = IngestionRunner(tick_store, clock)
    await run_due(srcs, runner, tick_store, clock.now)
    clock.advance(hours=12)
    clock.advance(minutes=-20)
    assert await run_due(srcs, runner, tick_store, clock.now) == ["a", "b"]


class _FailingSaveStore(SqliteSnapshotStore):
    async def save_ok(self, source_id, board_key, at, entries):
        if source_id == "a":
            raise RuntimeError("D1 down for a")
        await super().save_ok(source_id, board_key, at, entries)


async def test_store_failure_for_one_source_does_not_stop_others_or_prune(clock):
    store = _FailingSaveStore(":memory:")
    await store.save_ok("old", "old/x", clock.now - timedelta(days=40), [entry()])
    await store.save_error("old", "old/x", clock.now - timedelta(days=39), "old")
    srcs = sources()
    ran = await run_due(srcs, IngestionRunner(store, clock), store, clock.now)
    assert ran == ["b"]  # a nổ ở khâu lưu; b vẫn chạy
    assert await store.latest("b/x", SnapshotStatus.OK) is not None
    assert await store.latest("old/x", SnapshotStatus.ERROR) is None  # prune vẫn chạy
    await store.close()
