"""Hợp đồng chung cho mọi cài đặt SnapshotStore (SQLite, và D1 qua FakeD1 ở Task 3)."""

from datetime import timedelta

import pytest

from app.leaderboards.d1_store import D1SnapshotStore
from app.leaderboards.models import SnapshotStatus
from app.leaderboards.store import SqliteSnapshotStore
from app.leaderboards.tick import RETENTION

from .fake_d1 import FakeD1
from .fakes import entry

TTL = timedelta(minutes=5)
WINDOW = timedelta(minutes=1)


def make_store(kind: str):
    if kind == "sqlite":
        return SqliteSnapshotStore(":memory:")
    if kind == "d1":
        return D1SnapshotStore(FakeD1())
    raise AssertionError(kind)


@pytest.fixture(params=["sqlite", "d1"])
async def store(request):
    s = make_store(request.param)
    yield s
    await s.close()


async def test_save_ok_then_latest_roundtrip_ordered_by_rank(store, clock):
    await store.save_ok("s", "s/a", clock.now, [entry(2, "B", None), entry(1, "A", 5.5)])
    snap = await store.latest("s/a", SnapshotStatus.OK)
    assert [e.name for e in snap.entries] == ["A", "B"]
    assert snap.entries[1].value is None
    assert snap.entries[0].extra == {"k": "v"}
    assert snap.fetched_at == clock.now


async def test_latest_is_per_status_none_when_absent_and_error_truncated(store, clock):
    assert await store.latest("s/a", SnapshotStatus.OK) is None
    await store.save_ok("s", "s/a", clock.now, [entry()])
    clock.advance(minutes=5)
    await store.save_error("s", "s/a", clock.now, "x" * 900)
    ok = await store.latest("s/a", SnapshotStatus.OK)
    err = await store.latest("s/a", SnapshotStatus.ERROR)
    assert ok.fetched_at < err.fetched_at
    assert len(err.error) == 500


async def test_null_value_and_error_roundtrip_as_none(store, clock):
    await store.save_ok("s", "s/a", clock.now, [entry(1, "A", None)])
    snap = await store.latest("s/a", SnapshotStatus.OK)
    assert snap.entries[0].value is None
    assert snap.error is None


async def test_last_fetch_by_source(store, clock):
    assert await store.last_fetch("s") is None
    await store.save_error("s", "s/a", clock.now, "e")
    assert await store.last_fetch("s") == clock.now
    assert await store.last_fetch("other") is None


async def test_error_snapshot_does_not_replace_ok(store, clock):
    await store.save_ok("s", "s/a", clock.now, [entry(name="good")])
    clock.advance(minutes=5)
    await store.save_error("s", "s/a", clock.now, "boom")
    assert (await store.latest("s/a", SnapshotStatus.OK)).entries[0].name == "good"


async def test_prune_keeps_latest_ok_per_board_even_if_old(store, clock):
    old = clock.now - timedelta(days=60)
    await store.save_ok("s", "s/a", old - timedelta(days=1), [entry(name="older")])
    await store.save_ok("s", "s/a", old, [entry(name="newest-ok")])
    await store.save_error("s", "s/a", old, "boom")
    await store.save_ok("s", "s/a", clock.now, [entry(name="fresh")])
    await store.save_ok("s", "s/b", old, [entry(name="only-ok-of-b")])

    removed = await store.prune(clock.now - RETENTION)

    assert removed == 3  # older, newest-ok của a và error cũ
    assert (await store.latest("s/a", SnapshotStatus.OK)).entries[0].name == "fresh"
    assert (await store.latest("s/b", SnapshotStatus.OK)).entries[0].name == "only-ok-of-b"
    assert await store.latest("s/a", SnapshotStatus.ERROR) is None


async def test_lease_blocks_second_holder(store, clock):
    assert await store.try_lease("a", clock.now, TTL) is True
    assert await store.try_lease("a", clock.now, TTL) is False
    assert await store.try_lease("b", clock.now, TTL) is True  # theo từng nguồn


async def test_expired_lease_can_be_retaken(store, clock):
    assert await store.try_lease("a", clock.now, TTL) is True
    clock.advance(minutes=4)
    assert await store.try_lease("a", clock.now, TTL) is False
    clock.advance(minutes=1, seconds=1)
    assert await store.try_lease("a", clock.now, TTL) is True


async def test_release_lease_allows_retake(store, clock):
    assert await store.try_lease("a", clock.now, TTL) is True
    await store.release_lease("a")
    assert await store.try_lease("a", clock.now, TTL) is True


async def test_cooldown_returns_remaining_then_none_after_window(store, clock):
    assert await store.try_cooldown("a", clock.now, WINDOW) is None
    clock.advance(seconds=20)
    assert await store.try_cooldown("a", clock.now, WINDOW) == timedelta(seconds=40)
    assert await store.try_cooldown("b", clock.now, WINDOW) is None
    clock.advance(seconds=40)
    assert await store.try_cooldown("a", clock.now, WINDOW) is None


async def test_save_ok_500_entries_all_stored_in_order(store, clock):
    entries = [entry(i, f"M{i}", float(i)) for i in range(1, 501)]
    await store.save_ok("s", "s/a", clock.now, entries)
    snap = await store.latest("s/a", SnapshotStatus.OK)
    assert [e.rank for e in snap.entries] == list(range(1, 501))
    assert snap.entries[499].name == "M500"


async def test_latest_entry_limit_returns_first_n_by_rank(store, clock):
    await store.save_ok("s", "s/a", clock.now, [entry(i, f"M{i}", float(i)) for i in range(1, 16)])
    limited = await store.latest("s/a", SnapshotStatus.OK, entry_limit=10)
    assert [e.rank for e in limited.entries] == list(range(1, 11))
    assert len((await store.latest("s/a", SnapshotStatus.OK)).entries) == 15


async def test_latest_error_snapshot_has_no_entries(store, clock):
    await store.save_error("s", "s/a", clock.now, "boom")
    snap = await store.latest("s/a", SnapshotStatus.ERROR)
    assert snap.error == "boom"
    assert snap.entries == []
