"""App giả cho E2E Playwright: một nguồn cố định, DB trong bộ nhớ, không scheduler.

Chạy: `uv run uvicorn tests.e2e_app:app --port 5080` (cwd `apps/api`).
Seed dữ liệu bằng `POST /api/leaderboards/e2e/refresh` với `Authorization: Bearer e2e-token` (token cố định, chỉ cho E2E).
"""

from __future__ import annotations

from datetime import timedelta

from app.config import Settings
from app.leaderboards.models import BoardInfo, BoardResult
from app.leaderboards.store import SqliteSnapshotStore
from app.main import create_app

from .fakes import FakeSource, entry

REFRESH_TOKEN = "e2e-token"

_source = FakeSource("e2e", timedelta(hours=1), ("e2e/a",))
_source.display_name = "E2E"
_source.boards = [BoardInfo("e2e/a", "Bảng E2E")]
_source.results = [BoardResult("e2e/a", [entry(1, "Model A", 2.0), entry(2, "Model B", 1.0)])]

app = create_app(
    Settings(scheduler_enabled=False, refresh_token=REFRESH_TOKEN), sources=[_source], store=SqliteSnapshotStore(":memory:")
)
