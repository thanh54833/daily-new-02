import asyncio
from datetime import timedelta

import pytest

from app.leaderboards.cooldown import RefreshCooldown
from app.leaderboards.models import BoardResult, BoardState, SnapshotStatus
from app.leaderboards.runner import IngestionRunner
from app.leaderboards.scheduler import RETENTION, LeaderboardScheduler
from app.leaderboards.status import compute_state
from app.leaderboards.store import SnapshotStore

from .fakes import FakeSource, entry

HOUR = timedelta(hours=1)


@pytest.fixture
def store():
    s = SnapshotStore(":memory:")
    yield s
    s.close()


# --- store ---
def test_store_roundtrips_entries_ordered_by_rank(store, clock):
    store.save_ok("s", "s/a", clock.now, [entry(2, "B", None), entry(1, "A", 5.5)])
    snap = store.latest("s/a", SnapshotStatus.OK)
    assert [e.name for e in snap.entries] == ["A", "B"]
    assert snap.entries[1].value is None
    assert snap.entries[0].extra == {"k": "v"}
    assert snap.fetched_at == clock.now


def test_store_latest_is_per_status_and_none_when_absent(store, clock):
    assert store.latest("s/a", SnapshotStatus.OK) is None
    store.save_ok("s", "s/a", clock.now, [entry()])
    clock.advance(minutes=5)
    store.save_error("s", "s/a", clock.now, "x" * 900)
    assert store.latest("s/a", SnapshotStatus.OK).fetched_at < store.latest("s/a", SnapshotStatus.ERROR).fetched_at
    assert len(store.latest("s/a", SnapshotStatus.ERROR).error) == 500


def test_store_last_fetch_by_source(store, clock):
    assert store.last_fetch("s") is None
    store.save_error("s", "s/a", clock.now, "e")
    assert store.last_fetch("s") == clock.now
    assert store.last_fetch("other") is None


def test_prune_keeps_latest_ok_per_board_even_if_old(store, clock):
    old = clock.now - timedelta(days=60)
    store.save_ok("s", "s/a", old - timedelta(days=1), [entry(name="older")])
    store.save_ok("s", "s/a", old, [entry(name="newest-ok")])
    store.save_error("s", "s/a", old, "boom")
    store.save_ok("s", "s/a", clock.now, [entry(name="fresh")])
    store.save_ok("s", "s/b", old, [entry(name="only-ok-of-b")])

    removed = store.prune(clock.now - RETENTION)

    assert removed == 3  # older, newest-ok của a và error cũ
    assert store.latest("s/a", SnapshotStatus.OK).entries[0].name == "fresh"
    assert store.latest("s/b", SnapshotStatus.OK).entries[0].name == "only-ok-of-b"
    assert store.latest("s/a", SnapshotStatus.ERROR) is None
    assert store._db.execute("SELECT COUNT(*) FROM entries").fetchone()[0] == 2  # cascade dọn entry


# --- status ---
def test_status_matrix(store, clock):
    store.save_ok("s", "s/a", clock.now, [entry()])
    ok = store.latest("s/a", SnapshotStatus.OK)
    clock.advance(minutes=1)
    store.save_error("s", "s/a", clock.now, "e")
    err = store.latest("s/a", SnapshotStatus.ERROR)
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
    assert store.latest("fake/a", SnapshotStatus.OK) is not None
    assert store.latest("fake/b", SnapshotStatus.OK) is not None


async def test_runner_turns_fetch_exception_into_error_snapshots_for_every_board(store, clock):
    src = FakeSource(keys=("fake/a", "fake/b"))
    src.error = RuntimeError("down")
    await IngestionRunner(store, clock).run(src)
    for key in ("fake/a", "fake/b"):
        assert store.latest(key, SnapshotStatus.ERROR).error == "down"
        assert store.latest(key, SnapshotStatus.OK) is None


async def test_runner_missing_or_empty_board_is_error_but_others_are_saved(store, clock):
    src = FakeSource(keys=("fake/a", "fake/b", "fake/c"))
    src.results = [BoardResult("fake/a", [entry()]), BoardResult("fake/b", [])]
    await IngestionRunner(store, clock).run(src)
    assert store.latest("fake/a", SnapshotStatus.OK) is not None
    assert store.latest("fake/b", SnapshotStatus.ERROR).error == "Nguồn trả bảng rỗng"
    assert store.latest("fake/c", SnapshotStatus.ERROR).error == "Nguồn không trả bảng này"


async def test_runner_skips_when_source_already_running(store, clock):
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
    assert store.last_fetch("fake") is None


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
    store.save_ok("a", "a/x", clock.now - timedelta(days=40), [entry()])
    store.save_error("a", "a/x", clock.now - timedelta(days=39), "old")
    src = FakeSource("a", HOUR, ("a/x",))
    await LeaderboardScheduler([src], IngestionRunner(store, clock), store, clock).tick()
    assert store.latest("a/x", SnapshotStatus.ERROR) is None


# --- cooldown ---
def test_cooldown_blocks_within_a_minute_per_source(clock):
    cd = RefreshCooldown(clock)
    assert cd.try_acquire("a") is None
    clock.advance(seconds=20)
    assert cd.try_acquire("a") == timedelta(seconds=40)
    assert cd.try_acquire("b") is None
    clock.advance(seconds=40)
    assert cd.try_acquire("a") is None
