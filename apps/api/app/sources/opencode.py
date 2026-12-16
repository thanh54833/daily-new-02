from __future__ import annotations

from datetime import timedelta
from typing import Any

import httpx

from app.leaderboards.models import BoardEntry, BoardInfo, BoardResult, SourceParseError

from ._util import fmt_number, is_number, is_str, load_json

WEEK_KEY = "opencode/top-models-week"
DAY_KEY = "opencode/top-models-day"
INDEX_URL = "https://opencode.ai/data/index.json"


def parse(text: str) -> list[BoardResult]:
    doc = load_json(text, "OpenCode không trả JSON hợp lệ")
    lb = doc.get("leaderboard") if isinstance(doc, dict) else None
    if lb is None:
        raise SourceParseError("OpenCode: thiếu mục leaderboard")
    return [_parse_board(lb, "pastWeek", WEEK_KEY), _parse_board(lb, "pastDay", DAY_KEY)]


def _parse_board(lb: dict[str, Any], prop: str, key: str) -> BoardResult:
    arr = lb.get(prop)
    if not isinstance(arr, list):
        raise SourceParseError(f"OpenCode: thiếu leaderboard.{prop}")
    entries: list[BoardEntry] = []
    for item in arr:
        rank = item.get("rank") if isinstance(item, dict) else None
        name = item.get("name") if isinstance(item, dict) else None
        if not is_number(rank) or int(rank) != rank or not is_str(name):
            raise SourceParseError(f"OpenCode: dòng thiếu rank/name trong {prop}")
        extra: dict[str, str] = {}
        if is_str(item.get("lab")):
            extra["lab"] = item["lab"]
        if is_number(item.get("changePercent")):
            extra["changePercent"] = fmt_number(item["changePercent"])
        entries.append(BoardEntry(int(rank), name, _read_tokens(item, extra), "tokens", extra))
    if entries and all(e.value is None for e in entries):
        raise SourceParseError(f"OpenCode: không đọc được giá trị tokens nào trong {prop} (định dạng có thể đã đổi)")
    return BoardResult(key, entries)


def _read_tokens(item: dict[str, Any], extra: dict[str, str]) -> float | None:
    if "tokens" not in item:
        return None
    t = item["tokens"]
    if is_number(t):
        return float(t)
    raw = "" if t is None else str(t)
    try:
        # float() nhận cả "nan"/"inf"/"1_0"; chỉ nhận chuỗi số thường.
        if raw.strip() and not any(c in raw.lower() for c in "n_i"):
            return float(raw)
    except ValueError:
        pass
    extra["raw"] = raw
    return None


class OpenCodeSource:
    id = "opencode"
    display_name = "OpenCode Data"

    def __init__(self, http: httpx.AsyncClient, interval: timedelta | None = None) -> None:
        self._http = http
        self.interval = interval or timedelta(hours=3)
        self.boards = [
            BoardInfo(WEEK_KEY, "Top models by tokens, past 7 days"),
            BoardInfo(DAY_KEY, "Top models by tokens, past day"),
        ]

    async def fetch(self) -> list[BoardResult]:
        res = await self._http.get(INDEX_URL)
        res.raise_for_status()
        return parse(res.text)
