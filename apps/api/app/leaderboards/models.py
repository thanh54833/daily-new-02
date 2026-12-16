from __future__ import annotations

from dataclasses import dataclass, field
from datetime import datetime, timedelta
from enum import IntEnum, StrEnum
from typing import Protocol


class SourceParseError(Exception):
    """Nguồn trả dữ liệu không đúng dạng mong đợi (thà báo lỗi còn hơn đoán số)."""


@dataclass(frozen=True)
class BoardInfo:
    key: str  # dạng "sourceId/boardId"
    title: str


@dataclass(frozen=True)
class BoardEntry:
    rank: int
    name: str
    value: float | None
    unit: str
    extra: dict[str, str] = field(default_factory=dict)


@dataclass(frozen=True)
class BoardResult:
    board_key: str
    entries: list[BoardEntry]


class SnapshotStatus(IntEnum):
    OK = 0
    ERROR = 1


@dataclass(frozen=True)
class StoredSnapshot:
    id: int
    source_id: str
    board_key: str
    fetched_at: datetime
    status: SnapshotStatus
    error: str | None
    entries: list[BoardEntry]


class BoardState(StrEnum):
    EMPTY = "empty"
    OK = "ok"
    STALE = "stale"
    ERROR = "error"


class LeaderboardSource(Protocol):
    id: str
    display_name: str
    interval: timedelta
    boards: list[BoardInfo]

    async def fetch(self) -> list[BoardResult]: ...
