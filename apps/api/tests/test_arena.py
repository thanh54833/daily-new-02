import json
from urllib.parse import unquote

import httpx
import pytest

from app.leaderboards.models import SourceParseError
from app.sources.arena import ArenaSource, parse_rows

from .conftest import client_for, fx


def test_parse_text_fixture_returns_ranked_elo_entries():
    entries = parse_rows(fx("arena-text.json"), "text")
    assert len(entries) == 20
    first = entries[0]
    assert first.rank == 1
    assert first.name == "GPT-6.3 Astra (Max)"
    assert first.unit == "elo"
    assert 1545 <= first.value <= 1547
    assert first.extra["organization"] == "openai"
    assert first.extra["license"] == "Proprietary"
    assert "votes" in first.extra
    assert "ci" in first.extra
    ranks = [e.rank for e in entries]
    assert ranks == sorted(ranks)


def test_parse_sorts_by_rank_when_rows_arrive_shuffled():
    rows = json.loads(fx("arena-text.json"))["rows"][::-1]
    assert parse_rows(json.dumps({"rows": rows}), "text")[0].rank == 1


def test_throws_when_rows_missing():
    with pytest.raises(SourceParseError):
        parse_rows('{"error":"x"}', "text")


def test_throws_when_too_few_rows():
    with pytest.raises(SourceParseError):
        parse_rows('{"rows":[{"row":{"model_name":"a","rating":1,"rank":1}}]}', "text")


def test_throws_when_rating_field_missing():
    rows = [{"row": {"model_name": f"m{i}", "rank": i}} for i in range(1, 7)]
    with pytest.raises(SourceParseError):
        parse_rows(json.dumps({"rows": rows}), "text")


async def test_fetch_requests_text_and_webdev_overall_from_datasets_server():
    urls = []

    def handler(req):
        urls.append(req.url)
        return httpx.Response(200, text=fx("arena-webdev.json" if "config=webdev" in str(req.url) else "arena-text.json"))

    boards = await ArenaSource(client_for(handler)).fetch()
    assert [b.board_key for b in boards] == ["arena/text-overall", "arena/webdev-overall"]
    assert all(u.host == "datasets-server.huggingface.co" for u in urls)
    assert all("split=latest" in str(u) for u in urls)
    assert all("overall" in unquote(str(u)) for u in urls)


async def test_fetch_retries_once_on_server_error():
    calls = 0

    def handler(_):
        nonlocal calls
        calls += 1
        return httpx.Response(503) if calls == 1 else httpx.Response(200, text=fx("arena-text.json"))

    boards = await ArenaSource(client_for(handler), retry_delay=0).fetch()
    assert len(boards) == 2
    assert calls == 3  # text: 503 rồi 200; webdev: 200


async def test_fetch_throws_when_server_keeps_failing():
    with pytest.raises(httpx.HTTPStatusError):
        await ArenaSource(client_for(lambda _: httpx.Response(503)), retry_delay=0).fetch()


async def test_fetch_retries_once_after_a_timeout():
    calls = 0

    def handler(request):
        nonlocal calls
        calls += 1
        if calls == 1:
            raise httpx.ReadTimeout("timeout", request=request)
        return httpx.Response(200, text=fx("arena-text.json"))

    boards = await ArenaSource(client_for(handler), retry_delay=0).fetch()
    assert len(boards) == 2
    assert calls == 3  # text: timeout rồi 200; webdev: 200


async def test_fetch_throws_when_timeout_repeats():
    def handler(request):
        raise httpx.ReadTimeout("timeout", request=request)

    with pytest.raises(httpx.ReadTimeout):
        await ArenaSource(client_for(handler), retry_delay=0).fetch()
