from __future__ import annotations

import asyncio
from datetime import timedelta
from typing import Any
from urllib.parse import quote

import httpx

from app.leaderboards.models import BoardEntry, BoardInfo, BoardResult, SourceParseError

from ._util import is_number, is_str, load_json

MAX_ENTRIES = 20
MIN_ROWS = 5
DATASET = "lmarena-ai/leaderboard-dataset"
BOARD_DEFS = [
    ("text", "arena/text-overall", "Text Arena, overall"),
    ("webdev", "arena/webdev-overall", "WebDev Arena, overall"),
]


def parse_rows(text: str, config: str) -> list[BoardEntry]:
    doc = load_json(text, f"Arena ({config}): không phải JSON hợp lệ")
    rows = doc.get("rows") if isinstance(doc, dict) else None
    if not isinstance(rows, list):
        raise SourceParseError(f"Arena ({config}): thiếu mục rows")
    parsed = [_parse_row(item, config) for item in rows]
    if len(parsed) < MIN_ROWS:
        raise SourceParseError(f"Arena ({config}): chỉ có {len(parsed)} dòng, cần ít nhất {MIN_ROWS}")
    return sorted(parsed, key=lambda e: e.rank)[:MAX_ENTRIES]


def _parse_row(item: Any, config: str) -> BoardEntry:
    r = item.get("row") if isinstance(item, dict) else None
    if (
        not isinstance(r, dict)
        or not is_str(r.get("model_name"))
        or not is_number(r.get("rank"))
        or not is_number(r.get("rating"))
    ):
        raise SourceParseError(f"Arena ({config}): dòng thiếu model_name/rank/rating")
    extra: dict[str, str] = {}
    if is_str(r.get("organization")):
        extra["organization"] = r["organization"]
    if is_str(r.get("license")):
        extra["license"] = r["license"]
    if is_number(r.get("vote_count")):
        extra["votes"] = f"{r['vote_count']:.0f}"
    if is_number(r.get("rating_lower")) and is_number(r.get("rating_upper")):
        extra["ci"] = "±" + f"{(r['rating_upper'] - r['rating_lower']) / 2:.0f}"
    return BoardEntry(round(r["rank"]), r["model_name"], float(r["rating"]), "elo", extra)


def _rows_url(config: str) -> str:
    where = quote("\"category\"='overall'", safe="")
    return (
        f"https://datasets-server.huggingface.co/filter?dataset={quote(DATASET, safe='')}"
        f"&config={config}&split=latest&where={where}&offset=0&length=100"
    )


class ArenaSource:
    """LMArena qua dataset công khai trên Hugging Face (CC-BY-4.0); arena.ai chặn bot bằng Cloudflare."""

    id = "arena"
    display_name = "LMArena"

    def __init__(self, http: httpx.AsyncClient, interval: timedelta | None = None, retry_delay: float = 1.0) -> None:
        self._http = http
        self.interval = interval or timedelta(hours=6)
        self.retry_delay = retry_delay
        self.boards = [BoardInfo(key, title) for _, key, title in BOARD_DEFS]

    async def fetch(self) -> list[BoardResult]:
        results = []
        for config, key, _ in BOARD_DEFS:
            text = await self._get_with_retry(_rows_url(config))
            results.append(BoardResult(key, parse_rows(text, config)))
        return results

    async def _get_with_retry(self, url: str) -> str:
        attempt = 0
        while True:
            try:
                res = await self._http.get(url)
            except Exception:  # timeout/lỗi mạng (kiểu ngoại lệ phụ thuộc client: httpx hay fetch của Workers)
                if attempt >= 1:
                    raise
                attempt += 1
                await asyncio.sleep(self.retry_delay)
                continue
            if res.is_success:
                return res.text
            if attempt >= 1 or res.status_code < 500:
                res.raise_for_status()
            attempt += 1
            await asyncio.sleep(self.retry_delay)
