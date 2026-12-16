import httpx
import pytest

from app.leaderboards.models import SourceParseError
from app.sources.openrouter_apps import OpenRouterAppsSource, parse

from .conftest import client_for, fx


def _boards():
    today, coding = parse(fx("openrouter-apps.html"))
    return today, coding


def test_top_today_rows():
    today, _ = _boards()
    assert today.board_key == "openrouterapps/top-today"
    assert [e.rank for e in today.entries] == list(range(1, 21))
    first, second = today.entries[0], today.entries[1]
    assert first.name == "Claude Code"
    assert first.unit == "tokens"
    assert first.value == pytest.approx(2.8e12)
    assert first.extra["category"] == "CLI Agents"
    assert second.name == "Hermes Agent"
    assert second.value == pytest.approx(2.17e12)


def test_top_coding_agents_rows():
    _, coding = _boards()
    assert coding.board_key == "openrouterapps/top-coding-agents"
    assert [e.rank for e in coding.entries] == [1, 2, 3, 4, 5]
    assert coding.entries[0].name == "Claude Code"
    assert coding.entries[0].value == pytest.approx(2.8e12)
    assert coding.entries[0].unit == "tokens"


def test_throws_when_headers_change():
    with pytest.raises(SourceParseError):
        parse(fx("openrouter-apps.html").replace(">Tokens<", ">Cost<"))


def test_throws_when_global_ranking_missing():
    with pytest.raises(SourceParseError):
        parse(fx("openrouter-apps.html").replace('id="global-ranking"', 'id="other"'))


def test_throws_when_fewer_rows_in_today():
    html = fx("openrouter-apps.html")
    start = html.index('id="global-ranking"')
    cut = html.index('href="/apps/', html.index('href="/apps/', start) + 1)
    cut = html.index('href="/apps/', html.index('href="/apps/', cut + 1) + 1)
    end = html.index("</section>", start)
    with pytest.raises(SourceParseError):
        parse(html[:cut] + html[end:])


def test_throws_on_challenge_page():
    with pytest.raises(SourceParseError):
        parse("<html>Just a moment...</html>")


async def test_fetch_requests_apps_page():
    seen = []

    def handler(req):
        seen.append(str(req.url))
        return httpx.Response(200, text=fx("openrouter-apps.html"))

    boards = await OpenRouterAppsSource(client_for(handler)).fetch()
    assert seen == ["https://openrouter.ai/apps"]
    assert [b.board_key for b in boards] == ["openrouterapps/top-today", "openrouterapps/top-coding-agents"]


def test_throws_when_coding_table_missing_instead_of_borrowing_another_category():
    html = fx("openrouter-apps.html")
    heading = html.index("Top Coding Agents")
    start = html.index("<table", heading)
    end = html.index("</table>", start) + len("</table>")
    with pytest.raises(SourceParseError):
        parse(html[:start] + html[end:])
