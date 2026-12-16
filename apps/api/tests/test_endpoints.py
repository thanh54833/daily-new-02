from datetime import timedelta

import pytest
from fastapi.testclient import TestClient

from app.config import Settings
from app.leaderboards.models import BoardResult
from app.leaderboards.store import SqliteSnapshotStore
from app.main import create_app

from .fakes import FakeSource, entry


@pytest.fixture
def source():
    s = FakeSource("fake", timedelta(hours=1), ("fake/a", "fake/b"))
    s.results = [
        BoardResult("fake/a", [entry(i, f"M{i}", float(100 - i)) for i in range(1, 16)]),
        BoardResult("fake/b", [entry()]),
    ]
    return s


TOKEN = "s3cret-token"


def make_client(source, clock, *, refresh_token=TOKEN, headers=None):
    settings = Settings(scheduler_enabled=False, refresh_token=refresh_token)
    app = create_app(settings, sources=[source], store=SqliteSnapshotStore(":memory:"), clock=clock)
    return TestClient(app, headers=headers)


@pytest.fixture
def client(source, clock):
    """Client đã gửi bearer token đúng (dùng cho refresh)."""
    with make_client(source, clock, headers={"Authorization": f"Bearer {TOKEN}"}) as c:
        yield c


def test_list_empty_before_any_fetch(client):
    cards = client.get("/api/leaderboards").json()
    assert [c["key"] for c in cards] == ["fake/a", "fake/b"]
    assert all(c["state"] == "empty" and c["entries"] == [] and c["fetchedAt"] is None for c in cards)


def test_card_json_shape_matches_web_contract(client):
    assert client.post("/api/leaderboards/fake/refresh").status_code == 200
    card = client.get("/api/leaderboards").json()[0]
    assert set(card) == {"key", "sourceId", "sourceName", "title", "state", "fetchedAt", "error", "entries"}
    assert set(card["entries"][0]) == {"rank", "name", "value", "unit", "extra"}
    assert card["state"] == "ok"
    assert card["sourceId"] == "fake"
    assert card["title"] == "Title fake/a"
    assert card["fetchedAt"].startswith("2026-12-16T10:00:00")
    assert card["error"] is None


def test_list_caps_entries_at_10_but_detail_returns_all(client):
    client.post("/api/leaderboards/fake/refresh")
    assert len(client.get("/api/leaderboards").json()[0]["entries"]) == 10
    assert len(client.get("/api/leaderboards/fake/a").json()["entries"]) == 15


def test_detail_404_is_problem_json(client):
    r = client.get("/api/leaderboards/fake/nope")
    assert r.status_code == 404
    assert r.headers["content-type"].startswith("application/problem+json")
    assert r.json()["detail"] == "fake/nope"


def test_unknown_route_is_problem_json(client):
    r = client.get("/api/nothing")
    assert r.status_code == 404
    assert r.headers["content-type"].startswith("application/problem+json")


def test_state_stale_after_two_intervals_and_error_shows_message(client, source, clock):
    client.post("/api/leaderboards/fake/refresh")
    clock.advance(hours=3)
    assert client.get("/api/leaderboards/fake/a").json()["state"] == "stale"
    source.error = RuntimeError("down")
    client.post("/api/leaderboards/fake/refresh")  # cooldown đã qua
    card = client.get("/api/leaderboards/fake/a").json()
    assert card["state"] == "error"
    assert card["error"] == "down"
    assert len(card["entries"]) == 15  # vẫn hiện snapshot ok gần nhất
    assert card["fetchedAt"] is not None


def test_refresh_unknown_source_404(client):
    assert client.post("/api/leaderboards/nope/refresh").status_code == 404


def test_refresh_cooldown_429_with_retry_after(client, clock):
    assert client.post("/api/leaderboards/fake/refresh").status_code == 200
    clock.advance(seconds=20)
    r = client.post("/api/leaderboards/fake/refresh")
    assert r.status_code == 429
    assert r.headers["retry-after"] == "40"
    assert r.headers["content-type"].startswith("application/problem+json")


def test_refresh_response_contains_boards(client):
    body = client.post("/api/leaderboards/fake/refresh").json()
    assert [b["key"] for b in body["boards"]] == ["fake/a", "fake/b"]


def test_refresh_403_when_no_secret_configured(source, clock):
    with make_client(source, clock, refresh_token=None, headers={"Authorization": f"Bearer {TOKEN}"}) as c:
        r = c.post("/api/leaderboards/fake/refresh")
    assert r.status_code == 403
    assert r.headers["content-type"].startswith("application/problem+json")


def test_refresh_403_without_header(source, clock):
    with make_client(source, clock) as c:
        assert c.post("/api/leaderboards/fake/refresh").status_code == 403


def test_refresh_403_wrong_token(source, clock):
    with make_client(source, clock, headers={"Authorization": "Bearer nope"}) as c:
        assert c.post("/api/leaderboards/fake/refresh").status_code == 403


@pytest.mark.parametrize("header", ["Bearer ", "Bearer", "Basic " + TOKEN, TOKEN])
def test_refresh_403_for_malformed_authorization(source, clock, header):
    with make_client(source, clock, headers={"Authorization": header}) as c:
        assert c.post("/api/leaderboards/fake/refresh").status_code == 403


def test_refresh_empty_bearer_never_passes_when_secret_is_empty(source, clock):
    with make_client(source, clock, refresh_token="", headers={"Authorization": "Bearer "}) as c:
        assert c.post("/api/leaderboards/fake/refresh").status_code == 403


def test_refresh_unknown_source_without_token_is_403_not_404(source, clock):
    with make_client(source, clock) as c:
        assert c.post("/api/leaderboards/nope/refresh").status_code == 403


def test_ping_and_health(client):
    assert client.get("/api/ping").json()["status"] == "ok"
    assert client.get("/health").status_code == 200


def test_unhandled_exception_is_problem_500(source, clock):
    class Boom(FakeSource):
        def __init__(self):
            super().__init__()
            self.boards = None  # làm danh sách thẻ nổ

    app = create_app(Settings(scheduler_enabled=False), sources=[Boom()], store=SqliteSnapshotStore(":memory:"), clock=clock)
    with TestClient(app, raise_server_exceptions=False) as c:
        r = c.get("/api/leaderboards")
    assert r.status_code == 500
    assert r.headers["content-type"].startswith("application/problem+json")
