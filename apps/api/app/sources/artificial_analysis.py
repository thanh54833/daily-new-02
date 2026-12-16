from __future__ import annotations

import json
from collections.abc import Sequence
from datetime import timedelta
from typing import Any

import httpx

from app.leaderboards.models import BoardEntry, BoardInfo, BoardResult, SourceParseError

from ._util import is_number, is_str, load_json

BOARD_KEY = "artificialanalysis/intelligence"
MAX_PAGES = 10
MAX_ENTRIES = 20
MIN_SCORED = 5


def parse(pages: Sequence[str]) -> list[BoardEntry]:
    scored: list[tuple[str, float, str | None]] = []
    for body in pages:
        doc = load_json(body, "Artificial Analysis: phản hồi không phải JSON hợp lệ")
        data = doc.get("data") if isinstance(doc, dict) else None
        if not isinstance(data, list):
            raise SourceParseError("Artificial Analysis: thiếu mục data")
        for m in data:
            if not isinstance(m, dict) or not is_str(m.get("name")) or "evaluations" not in m:
                raise SourceParseError("Artificial Analysis: model thiếu name/evaluations")
            ev = m["evaluations"]
            idx = ev.get("artificial_analysis_intelligence_index") if isinstance(ev, dict) else None
            if not is_number(idx):
                continue
            mc = m.get("model_creator")
            creator = mc.get("name") if isinstance(mc, dict) and is_str(mc.get("name")) else None
            scored.append((m["name"], float(idx), creator))

    if len(scored) < MIN_SCORED:
        raise SourceParseError(f"Artificial Analysis: chỉ {len(scored)} model có Intelligence Index, cần ít nhất {MIN_SCORED}")
    scored.sort(key=lambda s: s[1], reverse=True)
    return [
        BoardEntry(i + 1, name, index, "score", {} if creator is None else {"creator": creator})
        for i, (name, index, creator) in enumerate(scored[:MAX_ENTRIES])
    ]


def _has_more(body: str) -> bool:
    try:
        doc: Any = json.loads(body)
    except json.JSONDecodeError:
        return False
    p = doc.get("pagination") if isinstance(doc, dict) else None
    return isinstance(p, dict) and p.get("has_more") is True


class ArtificialAnalysisSource:
    """API miễn phí của Artificial Analysis (key trong header x-api-key; bắt buộc ghi nguồn; chỉ dùng nội bộ)."""

    id = "artificialanalysis"
    display_name = "Artificial Analysis"

    def __init__(self, http: httpx.AsyncClient, api_key: str, interval: timedelta | None = None) -> None:
        self._http = http
        self._key = api_key
        self.interval = interval or timedelta(hours=6)
        self.boards = [BoardInfo(BOARD_KEY, "Intelligence Index")]

    async def fetch(self) -> list[BoardResult]:
        pages: list[str] = []
        for page in range(1, MAX_PAGES + 1):
            res = await self._http.get(
                f"https://artificialanalysis.ai/api/v2/language/models/free?page={page}",
                headers={"x-api-key": self._key},
            )
            if res.status_code == 401:
                raise SourceParseError(
                    "Artificial Analysis: API key không hợp lệ hoặc thiếu (LEADERBOARD_ARTIFICIAL_ANALYSIS_API_KEY)"
                )
            if res.status_code == 429:
                raise SourceParseError("Artificial Analysis: hết quota API, thử lại sau")
            res.raise_for_status()
            pages.append(res.text)
            if not _has_more(res.text):
                break
        return [BoardResult(BOARD_KEY, parse(pages))]
