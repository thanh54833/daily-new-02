from __future__ import annotations

from datetime import timedelta

from app.leaderboards.models import BoardEntry, BoardInfo, BoardResult


def entry(rank: int = 1, name: str = "M", value: float | None = 1.0) -> BoardEntry:
    return BoardEntry(rank, name, value, "tokens", {"k": "v"})


class FakeSource:
    def __init__(self, id: str = "fake", interval: timedelta = timedelta(hours=1), keys: tuple[str, ...] = ("fake/a",)):
        self.id = id
        self.display_name = id.title()
        self.interval = interval
        self.boards = [BoardInfo(k, f"Title {k}") for k in keys]
        self.results: list[BoardResult] = [BoardResult(k, [entry()]) for k in keys]
        self.error: Exception | None = None
        self.calls = 0
        self.gate = None  # asyncio.Event tuỳ chọn để giữ fetch đang chạy

    async def fetch(self) -> list[BoardResult]:
        self.calls += 1
        if self.gate is not None:
            await self.gate.wait()
        if self.error:
            raise self.error
        return self.results
