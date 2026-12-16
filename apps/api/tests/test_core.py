import asyncio
from datetime import timedelta

import pytest

from app.leaderboards.cooldown import RefreshCooldown
from app.leaderboards.models import BoardResult, BoardState, SnapshotStatus
from app.leaderboards.runner import IngestionRunner
from app.leaderboards.scheduler import LeaderboardScheduler
from app.leaderboards.status import compute_state
from app.leaderboards.tick import RETENTION

from .fakes import FakeSource, entry

HOUR = timedelta(hours=1)


# --- store (SQLite riêng) ---
async def test_sqlite_prune_cascades_entries(store, clock):
    old = clock.now - timedelta(days=60)
    await store.save_ok("s", "s/a", old - timedelta(days=1), [entry(name="older")])
    await store.save_ok("s", "s/a", clock.now, [entry(name="fresh")])
    await store.prune(clock.now - RETENTION)
    assert store._db.execute("SELECT COUNT(*) FROM entries").fetchone()[0] == 1


# --- status ---
async def test_status_matrix(store, clock):
    await store.save_ok("s", "s/a", clock.now, [entry()])
    ok = await store.latest("s/a", SnapshotStatus.OK)
    clock.advance(minutes=1)
    await store.save_error("s", "s/a", clock.now, "e")
    err = await store.latest("s/a", SnapshotStatus.ERROR)
    now = clock.now
    assert compute_state(None, None, HOUR, now) is BoardState.EMPTY
    assert compute_state(ok, None, HOUR, now) is BoardState.OK
    assert compute_state(ok, err, HOUR, now) is BoardState.ERROR
    assert compute_state(None, err, HOUR, now) is BoardState.ERROR
    assert compute_state(ok, None, HOUR, now + timedelta(hours=3)) is BoardState.STALE
    assert compute_state(ok, None, HOUR, ok.fetched_at + 2 * HOUR) is BoardState.OK


# --- runner ---
async def test_runner_saves_ok_snapshot(store, clock):
    src = FakeSource(keys=("fake/a", "fake/b"))
    await IngestionRunner(store, clock).run(src)
    assert await store.latest("fake/a", SnapshotStatus.OK) is not None
    assert await store.latest("fake/b", SnapshotStatus.OK) is not None


async def test_runner_turns_fetch_exception_into_error_snapshots_for_every_board(store, clock):
    src = FakeSource(keys=("fake/a", "fake/b"))
    src.error = RuntimeError("down")
    await IngestionRunner(store, clock).run(src)
    for key in ("fake/a", "fake/b"):
        assert (await store.latest(key, SnapshotStatus.ERROR)).error == "down"
        assert await store.latest(key, SnapshotStatus.OK) is None


async def test_runner_missing_or_empty_board_is_error_but_others_are_saved(store, clock):
    src = FakeSource(keys=("fake/a", "fake/b", "fake/c"))
    src.results = [BoardResult("fake/a", [entry()]), BoardResult("fake/b", [])]
    await IngestionRunner(store, clock).run(src)
    assert await store.latest("fake/a", SnapshotStatus.OK) is not None
    assert (await store.latest("fake/b", SnapshotStatus.ERROR)).error == "Nguồn trả bảng rỗng"
    assert (await store.latest("fake/c", SnapshotStatus.ERROR)).error == "Nguồn không trả bảng này"


async def test_overlapping_runs_execute_once(store, clock):
    src = FakeSource()
    src.gate = asyncio.Event()
    runner = IngestionRunner(store, clock)
    first = asyncio.create_task(runner.run(src))
    await asyncio.sleep(0)
    await runner.run(src)  # bị bỏ qua
    src.gate.set()
    await first
    assert src.calls == 1


async def test_runner_propagates_cancellation(store, clock):
    src = FakeSource()
    src.gate = asyncio.Event()
    task = asyncio.create_task(IngestionRunner(store, clock).run(src))
    await asyncio.sleep(0)
    task.cancel()
    with pytest.raises(asyncio.CancelledError):
        await task
    assert await store.last_fetch("fake") is None


# --- scheduler ---
async def test_scheduler_runs_only_due_sources(store, clock):
    a, b = FakeSource("a", HOUR, ("a/x",)), FakeSource("b", 3 * HOUR, ("b/x",))
    sched = LeaderboardScheduler([a, b], IngestionRunner(store, clock), store, clock)
    await sched.tick()
    assert (a.calls, b.calls) == (1, 1)  # lần đầu: chạy hết
    clock.advance(minutes=30)
    await sched.tick()
    assert (a.calls, b.calls) == (1, 1)
    clock.advance(minutes=31)
    await sched.tick()
    assert (a.calls, b.calls) == (2, 1)


async def test_scheduler_prunes_old_snapshots(store, clock):
    await store.save_ok("a", "a/x", clock.now - timedelta(days=40), [entry()])
    await store.save_error("a", "a/x", clock.now - timedelta(days=39), "old")
    src = FakeSource("a", HOUR, ("a/x",))
    await LeaderboardScheduler([src], IngestionRunner(store, clock), store, clock).tick()
    assert await store.latest("a/x", SnapshotStatus.ERROR) is None


# --- cooldown ---
async def test_cooldown_blocks_within_a_minute_per_source(store, clock):
    cd = RefreshCooldown(store, clock)
    assert await cd.try_acquire("a") is None
    clock.advance(seconds=20)
    assert await cd.try_acquire("a") == timedelta(seconds=40)
    assert await cd.try_acquire("b") is None
    clock.advance(seconds=40)
    assert await cd.try_acquire("a") is None


async def test_runner_releases_lease_after_run_even_on_cancellation(store, clock):
    src = FakeSource()
    src.gate = asyncio.Event()
    task = asyncio.create_task(IngestionRunner(store, clock).run(src))
    await asyncio.sleep(0)
    task.cancel()
    with pytest.raises(asyncio.CancelledError):
        await task
    assert await store.try_lease("fake", clock.now, timedelta(minutes=5)) is True
