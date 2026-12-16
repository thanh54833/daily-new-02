from __future__ import annotations

from datetime import timedelta

import httpx
from bs4 import BeautifulSoup

from app.leaderboards.models import BoardEntry, BoardInfo, BoardResult, SourceParseError
from app.leaderboards.tokens import parse_token_count

BASE_URL = "https://www.skills.sh"
# (khoá board, đường dẫn, tiêu đề, số dòng tối thiểu). Tab hot ít dòng hơn hẳn hai tab kia.
TABS = [
    ("skillssh/all-time", "/", "Top skills by installs, all time", 50),
    ("skillssh/trending", "/trending", "Trending skills, past 24 hours", 50),
    ("skillssh/hot", "/hot", "Hot skills, past hour vs same hour yesterday", 10),
]


def parse(html: str, board_key: str, *, min_rows: int) -> BoardResult:
    soup = BeautifulSoup(html, "html.parser")
    # Dòng skill là <a> có <h3>; dòng gộp "+N more from" là div, bị bỏ qua.
    rows = [a for a in soup.find_all("a") if a.find("h3") is not None]
    if len(rows) < min_rows:
        raise SourceParseError(f"skills.sh: {board_key} chỉ có {len(rows)} dòng, cần ít nhất {min_rows}")

    entries: list[BoardEntry] = []
    for row in rows:
        rank_span = row.find("span")
        rank_text = rank_span.get_text().strip() if rank_span else ""
        heading = row.find("h3")
        name = heading.get_text().strip() if heading else ""
        source = row.find("p")
        # Mọi span font-mono sau span hạng: lượt cài, rồi (tab hot) change.
        figures = [s.get_text().strip() for s in row.find_all("span", class_="font-mono")[1:]]
        if not rank_text.isascii() or not rank_text.isdigit() or not name or not figures:
            raise SourceParseError(f"skills.sh: dòng không đọc được trong {board_key}")
        extra: dict[str, str] = {}
        if source is not None and source.get_text().strip():
            extra["source"] = source.get_text().strip()
        # Đúng số cột đã biết: hot có lượt cài + change, hai tab kia chỉ có lượt cài. Lệch thì site đã đổi.
        expected = 2 if board_key.endswith("/hot") else 1
        if len(figures) != expected:
            raise SourceParseError(
                f"skills.sh: {board_key} có {len(figures)} cột số mỗi dòng, cần {expected} (định dạng có thể đã đổi)"
            )
        raw = figures[0]
        if expected == 2:
            extra["change"] = figures[1]
        value = parse_token_count(raw)
        if value is None:
            extra["raw"] = raw
        entries.append(BoardEntry(int(rank_text), name, value, "installs", extra))

    if all(e.value is None for e in entries):
        raise SourceParseError(f"skills.sh: không đọc được lượt cài nào trong {board_key} (định dạng có thể đã đổi)")
    return BoardResult(board_key, entries)


class SkillsShSource:
    id = "skillssh"
    display_name = "skills.sh"

    def __init__(self, http: httpx.AsyncClient, interval: timedelta | None = None) -> None:
        self._http = http
        self.interval = interval or timedelta(hours=3)
        self.boards = [BoardInfo(key, title) for key, _, title, _ in TABS]

    async def fetch(self) -> list[BoardResult]:
        results: list[BoardResult] = []
        for key, path, _, min_rows in TABS:
            res = await self._http.get(BASE_URL + path)
            res.raise_for_status()
            results.append(parse(res.text, key, min_rows=min_rows))
        return results
