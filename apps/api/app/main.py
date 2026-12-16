from __future__ import annotations

from collections.abc import AsyncIterator, Callable, Sequence
from contextlib import asynccontextmanager
from datetime import datetime

import httpx
from fastapi import APIRouter, FastAPI
from fastapi.middleware.cors import CORSMiddleware

from .config import Settings
from .leaderboards import endpoints as leaderboard_endpoints
from .leaderboards.models import LeaderboardSource
from .leaderboards.services import Leaderboards, build_sources, make_http_client, utc_now
from .leaderboards.store import SqliteSnapshotStore
from .leaderboards.store_protocol import SnapshotStore
from .problem import install_problem_handlers


def create_app(
    settings: Settings | None = None,
    *,
    sources: Sequence[LeaderboardSource] | None = None,
    store: SnapshotStore | None = None,
    clock: Callable[[], datetime] = utc_now,
) -> FastAPI:
    """`sources`/`store` chỉ để test chèn bản giả; chạy thật thì bỏ trống."""
    settings = settings or Settings.from_env()
    http: httpx.AsyncClient | None = None

    @asynccontextmanager
    async def lifespan(app: FastAPI) -> AsyncIterator[None]:
        nonlocal http
        used_store = store or SqliteSnapshotStore(settings.db_path)
        used_sources = sources
        if used_sources is None:
            http = make_http_client()
            used_sources = build_sources(settings, http)
        app.state.leaderboards = Leaderboards.create(used_sources, used_store, clock)
        if settings.scheduler_enabled:
            app.state.leaderboards.scheduler.start()
        try:
            yield
        finally:
            if settings.scheduler_enabled:
                await app.state.leaderboards.scheduler.stop()
            if http is not None:
                await http.aclose()
            if store is None:
                await used_store.close()

    app = FastAPI(title="daily-new API", lifespan=lifespan)
    app.state.refresh_token = settings.refresh_token
    install_problem_handlers(app)
    app.add_middleware(CORSMiddleware, allow_origins=list(settings.cors_origins), allow_methods=["*"], allow_headers=["*"])

    api = APIRouter(prefix="/api")

    @api.get("/ping", name="Ping")
    def ping() -> dict[str, object]:
        return {"status": "ok", "time": utc_now()}

    api.include_router(leaderboard_endpoints.router)
    app.include_router(api)

    @app.get("/health", include_in_schema=False)
    def health() -> dict[str, str]:
        return {"status": "Healthy"}

    return app


app = create_app()
