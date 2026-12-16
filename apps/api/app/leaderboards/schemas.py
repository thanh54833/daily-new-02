"""Hợp đồng JSON với apps/web (camelCase, khớp kiểu TS ở useLeaderboards.ts)."""

from __future__ import annotations

from datetime import datetime

from pydantic import BaseModel


class EntryDto(BaseModel):
    rank: int
    name: str
    value: float | None
    unit: str
    extra: dict[str, str]


class BoardCard(BaseModel):
    key: str
    sourceId: str
    sourceName: str
    title: str
    state: str  # "empty" | "ok" | "stale" | "error"
    fetchedAt: datetime | None
    error: str | None
    entries: list[EntryDto]


class RefreshResponse(BaseModel):
    boards: list[BoardCard]
