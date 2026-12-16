from __future__ import annotations

from datetime import timedelta

import httpx
from bs4 import BeautifulSoup, Tag

from app.leaderboards.models import BoardEntry, BoardInfo, BoardResult, SourceParseError
from app.leaderboards.tokens import parse_token_count

TODAY_KEY = "openrouterapps/top-today"
CODING_KEY = "openrouterapps/top-coding-agents"
APPS_URL = "https://openrouter.ai/apps"
CODING_HEADING = "Top Coding Agents"
EXPECTED_HEADERS = ["App", "Tokens"]
MIN_TODAY_ROWS = 10
MIN_CODING_ROWS = 3


def parse(html: str) -> list[BoardResult]:
    soup = BeautifulSoup(html, "html.parser")
    return [_parse_today(soup), _parse_coding(soup)]


def _finish(key: str, entries: list[BoardEntry]) -> BoardResult:
    if all(e.value is None for e in entries):
        raise SourceParseError(f"OpenRouter Apps: không đọc được giá trị tokens nào trong {key} (định dạng có thể đã đổi)")
    return BoardResult(key, entries)


def _parse_today(soup: BeautifulSoup) -> BoardResult:
    section = soup.find("section", id="global-ranking")
    if not isinstance(section, Tag):
        raise SourceParseError("OpenRouter Apps: không thấy mục Global Ranking")
    rows = [a for a in section.find_all("a") if str(a.get("href", "")).startswith("/apps/")]
    if len(rows) < MIN_TODAY_ROWS:
        raise SourceParseError(f"OpenRouter Apps: Global Ranking chỉ có {len(rows)} dòng, cần ít nhất {MIN_TODAY_ROWS}")

    entries: list[BoardEntry] = []
    for row in rows:
        rank_span = row.find("span")
        rank_text = rank_span.get_text().strip().rstrip(".") if rank_span else ""
        name_span = row.find("span", class_="font-medium")
        tokens_span = row.select_one("span.text-sm.font-medium")
        if not rank_text.isascii() or not rank_text.isdigit() or name_span is None or tokens_span is None:
            raise SourceParseError("OpenRouter Apps: dòng Global Ranking không đọc được")
        extra: dict[str, str] = {}
        categories = [s.get_text().strip() for s in row.find_all("span", class_="inline-flex")]
        if categories:
            extra["category"] = ", ".join(categories)
        raw = tokens_span.get_text().strip()
        value = parse_token_count(raw)
        if value is None:
            extra["raw"] = raw
        entries.append(BoardEntry(int(rank_text), name_span.get_text().strip(), value, "tokens", extra))
    return _finish(TODAY_KEY, entries)


def _parse_coding(soup: BeautifulSoup) -> BoardResult:
    heading = next((h for h in soup.find_all(["h2", "h3"]) if h.get_text().strip() == CODING_HEADING), None)
    # Chỉ tìm trong mục của chính tiêu đề, không trượt sang bảng danh mục khác (cùng tiêu đề cột).
    section = heading.find_parent("section") if heading else None
    table = section.find("table") if section else None
    if not isinstance(table, Tag):
        raise SourceParseError(f"OpenRouter Apps: không thấy bảng '{CODING_HEADING}'")
    headers = [h.get_text().strip() for h in table.select("th[scope=col]")]
    if headers != EXPECTED_HEADERS:
        raise SourceParseError(f"OpenRouter Apps: tiêu đề cột là [{', '.join(headers)}], cần [{', '.join(EXPECTED_HEADERS)}]")
    rows = [r for r in table.find_all("tr") if r.find("td") is not None]
    if len(rows) < MIN_CODING_ROWS:
        raise SourceParseError(f"OpenRouter Apps: bảng '{CODING_HEADING}' chỉ có {len(rows)} dòng, cần ít nhất {MIN_CODING_ROWS}")

    entries: list[BoardEntry] = []
    for i, row in enumerate(rows, start=1):
        cells = row.find_all("td")
        link = cells[0].find("a") if len(cells) >= 2 else None
        if link is None:
            raise SourceParseError("OpenRouter Apps: dòng Top Coding Agents không đọc được")
        extra: dict[str, str] = {}
        raw = cells[1].get_text().strip()
        value = parse_token_count(raw)
        if value is None:
            extra["raw"] = raw
        entries.append(BoardEntry(i, link.get_text().strip(), value, "tokens", extra))
    return _finish(CODING_KEY, entries)


class OpenRouterAppsSource:
    id = "openrouterapps"
    display_name = "OpenRouter Apps"

    def __init__(self, http: httpx.AsyncClient, interval: timedelta | None = None) -> None:
        self._http = http
        self.interval = interval or timedelta(hours=3)
        self.boards = [
            BoardInfo(TODAY_KEY, "Top apps by tokens today"),
            BoardInfo(CODING_KEY, "Top coding agents by tokens"),
        ]

    async def fetch(self) -> list[BoardResult]:
        res = await self._http.get(APPS_URL)
        res.raise_for_status()
        return parse(res.text)
