from __future__ import annotations

from datetime import timedelta

import httpx
from bs4 import BeautifulSoup

from app.leaderboards.models import BoardEntry, BoardInfo, BoardResult, SourceParseError
from app.leaderboards.tokens import parse_token_count

TOP_MODELS_KEY = "openrouter/top-models"
MIN_ROWS = 10
TODAY_HEADING = "Top models today, as text"
EXPECTED_HEADERS = ["Rank", "Model", "Author", "Tokens"]
RANKINGS_URL = "https://openrouter.ai/rankings"


def parse(html: str) -> list[BoardResult]:
    soup = BeautifulSoup(html, "html.parser")
    # Bảng đầu trang không có nhãn (là tab tuần); bảng "today" chỉ nhận diện được qua tiêu đề của phần văn bản đi kèm.
    heading = next((h for h in soup.find_all("h3") if h.get_text().strip() == TODAY_HEADING), None)
    if heading is None:
        raise SourceParseError(f"OpenRouter: không thấy mục '{TODAY_HEADING}'")
    table = heading.parent.find("table") if heading.parent else None
    if table is None:
        raise SourceParseError("OpenRouter: mục today không có bảng")

    headers = [h.get_text().strip() for h in table.select("th[scope=col], thead th")]
    if headers[: len(EXPECTED_HEADERS)] != EXPECTED_HEADERS:
        raise SourceParseError(f"OpenRouter: tiêu đề cột là [{', '.join(headers)}], cần [{', '.join(EXPECTED_HEADERS)}, ...]")

    rows = [r for r in table.find_all("tr") if r.find("td") is not None]
    if len(rows) < MIN_ROWS:
        raise SourceParseError(f"OpenRouter: bảng chỉ có {len(rows)} dòng, cần ít nhất {MIN_ROWS}")

    entries: list[BoardEntry] = []
    for row in rows:
        cells = row.find_all(True, recursive=False)
        rank_text = cells[0].get_text().strip() if cells else ""
        if len(cells) < 4 or not rank_text.isascii() or not rank_text.isdigit():
            raise SourceParseError("OpenRouter: dòng không đọc được rank")
        extra = {"author": cells[2].get_text().strip()}
        if len(cells) > 4:
            extra["change"] = cells[4].get_text().strip()
        raw = cells[3].get_text().strip()
        value = parse_token_count(raw)
        if value is None:
            extra["raw"] = raw
        entries.append(BoardEntry(int(rank_text), cells[1].get_text().strip(), value, "tokens", extra))

    if all(e.value is None for e in entries):
        raise SourceParseError("OpenRouter: không đọc được giá trị tokens nào (định dạng có thể đã đổi)")
    return [BoardResult(TOP_MODELS_KEY, entries)]


class OpenRouterSource:
    id = "openrouter"
    display_name = "OpenRouter"

    def __init__(self, http: httpx.AsyncClient, interval: timedelta | None = None) -> None:
        self._http = http
        self.interval = interval or timedelta(hours=6)
        self.boards = [BoardInfo(TOP_MODELS_KEY, "Top models today")]

    async def fetch(self) -> list[BoardResult]:
        res = await self._http.get(RANKINGS_URL)
        res.raise_for_status()
        return parse(res.text)
