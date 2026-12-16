import re

import pytest

from app.leaderboards.models import SourceParseError
from app.sources.openrouter import OpenRouterSource, parse

from .conftest import client_for, fx


def test_parse_fixture_returns_top_models():
    (board,) = parse(fx("openrouter-rankings.html"))
    assert board.board_key == "openrouter/top-models"
    assert [e.rank for e in board.entries] == list(range(1, 11))
    first = board.entries[0]
    assert first.name == "DeepSeek V4.1 Flash 1214"
    assert first.unit == "tokens"
    assert first.value == pytest.approx(11e12)
    assert first.extra["author"] == "deepseek"
    assert first.extra["change"] == "+285%"


def test_uses_today_table_not_unlabeled_weekly_one():
    (board,) = parse(fx("openrouter-rankings.html"))
    assert not any(e.value and 80e12 < e.value < 90e12 for e in board.entries)


@pytest.mark.parametrize(
    ("old", "new"),
    [(">Rank<", ">#<"), (">Tokens<", ">Cost<"), ("Top models today, as text", "Top models this week, as text")],
)
def test_throws_when_page_changes(old, new):
    with pytest.raises(SourceParseError):
        parse(fx("openrouter-rankings.html").replace(old, new))


def test_throws_when_fewer_than_10_rows():
    html = fx("openrouter-rankings.html")
    today = html.index("Top models today, as text")
    start = html.index("<tr", html.index("</tr>", today) + 5)
    end = html.index("</tr>", start) + 5
    with pytest.raises(SourceParseError):
        parse(html[:start] + html[end:])


def test_throws_when_no_token_value_is_readable():
    html = re.sub(r"(?<=<td)([^>]*>)\d+(\.\d+)?[KMBT](?= ?(tokens)?</td>)", r"\1many", fx("openrouter-rankings.html"))
    with pytest.raises(SourceParseError):
        parse(html)


def test_throws_when_no_table():
    with pytest.raises(SourceParseError):
        parse("<html><body>Just a moment...</body></html>")


async def test_fetch_requests_rankings_page():
    seen = []

    def handler(req):
        import httpx

        seen.append(str(req.url))
        return httpx.Response(200, text=fx("openrouter-rankings.html"))

    boards = await OpenRouterSource(client_for(handler)).fetch()
    assert seen == ["https://openrouter.ai/rankings"]
    assert len(boards) == 1
