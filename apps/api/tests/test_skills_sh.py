import itertools
import re

import httpx
import pytest

from app.leaderboards.models import SourceParseError
from app.sources.skills_sh import SkillsShSource, parse

from .conftest import client_for, fx


def _board(name: str, key: str, min_rows: int = 10):
    return parse(fx(f"skillssh-{name}.html"), key, min_rows=min_rows)


def test_all_time_first_rows():
    board = _board("all-time", "skillssh/all-time")
    assert board.board_key == "skillssh/all-time"
    first, second = board.entries[0], board.entries[1]
    assert (first.rank, first.name) == (1, "find-skills")
    assert first.extra["source"] == "vercel-labs/skills"
    assert first.unit == "installs"
    assert first.value == pytest.approx(4.8e6)
    assert (second.rank, second.name) == (2, "agent-browser")


def test_ranks_strictly_increase():
    ranks = [e.rank for e in _board("all-time", "skillssh/all-time").entries]
    assert len(ranks) >= 100
    assert all(a < b for a, b in itertools.pairwise(ranks))


def test_trending_first_row_and_duplicate_names_kept():
    entries = _board("trending", "skillssh/trending").entries
    assert (entries[0].rank, entries[0].name, entries[0].extra["source"]) == (1, "ai-video-generation", "beltsh/superpowers")
    assert entries[0].value == pytest.approx(25.9e3)
    assert any(e.rank == 5 and e.name == "agent-browser" for e in entries)


def test_hot_has_change():
    first = _board("hot", "skillssh/hot").entries[0]
    assert (first.rank, first.name, first.value) == (1, "pptx-nova", 27)
    assert first.extra["change"] == "+27"


def test_throws_on_challenge_page():
    with pytest.raises(SourceParseError):
        parse("<html>Just a moment...</html>", "skillssh/all-time", min_rows=10)


def test_throws_when_too_few_rows():
    html = fx("skillssh-all-time.html")
    rows = [m.start() for m in re.finditer(r'<a class="group grid', html)]
    with pytest.raises(SourceParseError):
        parse(html[: rows[3]], "skillssh/all-time", min_rows=10)


def test_throws_when_no_value_readable():
    html = re.sub(r'(font-mono text-sm text-foreground">)[\d.,]+[KMB]?(</span>)', r"\1many\2", fx("skillssh-all-time.html"))
    with pytest.raises(SourceParseError):
        parse(html, "skillssh/all-time", min_rows=10)


async def test_fetch_requests_three_tabs():
    seen = []

    def handler(req):
        seen.append(str(req.url))
        name = {"/": "all-time", "/trending": "trending", "/hot": "hot"}[req.url.path]
        return httpx.Response(200, text=fx(f"skillssh-{name}.html"))

    boards = await SkillsShSource(client_for(handler)).fetch()
    assert seen == ["https://www.skills.sh/", "https://www.skills.sh/trending", "https://www.skills.sh/hot"]
    assert [b.board_key for b in boards] == ["skillssh/all-time", "skillssh/trending", "skillssh/hot"]


def test_throws_when_trending_gains_an_extra_figure_column():
    # Nếu site thêm cột số sau lượt cài, không được lấy nhầm cột đó làm lượt cài.
    html = re.sub(
        r'(<span class="font-mono text-sm text-foreground">[\d.,]+[KMB]?</span>)',
        r'\1<span class="font-mono text-sm text-green-500">+12</span>',
        fx("skillssh-trending.html"),
    )
    with pytest.raises(SourceParseError):
        parse(html, "skillssh/trending", min_rows=10)


def test_throws_when_hot_loses_change_column():
    html = re.sub(r'<span class="font-mono text-sm min-w-\[3ch\][^"]*">[^<]*</span>', "", fx("skillssh-hot.html"))
    with pytest.raises(SourceParseError):
        parse(html, "skillssh/hot", min_rows=10)
