import httpx
import pytest

from app.leaderboards.models import SourceParseError
from app.sources.opencode import OpenCodeSource, parse

from .conftest import client_for, fx


def test_parse_fixture_returns_two_boards_with_ranked_entries():
    boards = parse(fx("opencode-index.json"))
    by_key = {b.board_key: b for b in boards}
    week, day = by_key["opencode/top-models-week"], by_key["opencode/top-models-day"]
    assert len(boards) == 2
    assert week.entries[0].rank == 1
    assert week.entries[0].unit == "tokens"
    assert week.entries[0].value > 0
    assert "lab" in week.entries[0].extra
    assert "changePercent" in week.entries[0].extra
    assert "changePercent" not in day.entries[0].extra


def test_throws_when_leaderboard_missing():
    with pytest.raises(SourceParseError):
        parse('{"page":"x"}')


def test_throws_on_invalid_json():
    with pytest.raises(SourceParseError):
        parse("<html>blocked</html>")


def test_throws_when_no_token_value_is_readable():
    with pytest.raises(SourceParseError):
        parse(
            '{"leaderboard":{"pastWeek":[{"rank":1,"name":"M","tokens":"n/a"},{"rank":2,"name":"N","tokens":"?"}],'
            '"pastDay":[{"rank":1,"name":"M","tokens":5}]}}'
        )


def test_unreadable_tokens_gives_null_value_and_keeps_raw():
    text = (
        '{"leaderboard":{"pastWeek":[{"rank":1,"name":"M","lab":"l","tokens":"n/a"},{"rank":2,"name":"N","lab":"l","tokens":9}],'
        '"pastDay":[{"rank":1,"name":"M","lab":"l","tokens":5}]}}'
    )
    week = next(b for b in parse(text) if b.board_key.endswith("week"))
    assert week.entries[0].value is None
    assert week.entries[0].extra["raw"] == "n/a"


async def test_fetch_requests_index_json():
    seen = []

    def handler(req):
        seen.append(str(req.url))
        return httpx.Response(200, text=fx("opencode-index.json"))

    boards = await OpenCodeSource(client_for(handler)).fetch()
    assert seen == ["https://opencode.ai/data/index.json"]
    assert len(boards) == 2


async def test_fetch_throws_on_http_error():
    http = client_for(lambda _: httpx.Response(403, text="nope"))
    with pytest.raises(httpx.HTTPStatusError):
        await OpenCodeSource(http).fetch()
