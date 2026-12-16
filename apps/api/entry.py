"""Cloudflare Worker: FastAPI (/api/*) qua ASGI, và cron `scheduled` lấy dữ liệu các nguồn đến hạn.

Chỉ nối dây runtime Workers (env, D1, fetch); logic nghiệp vụ nằm ở `app/` và được test bằng CPython.
"""

import asgi
from workers import WorkerEntrypoint

# Import ở cấp module để Cloudflare snapshot sau khi import lúc deploy (giảm CPU lúc khởi động nguội).
from app.config import Settings
from app.http_client import FetchHttpClient, js_fetch
from app.leaderboards.d1_store import D1SnapshotStore
from app.leaderboards.services import Leaderboards, build_sources, utc_now
from app.leaderboards.tick import run_due
from app.main import create_app

SOURCE_IDS = ("opencode", "openrouter", "openrouterapps", "skillssh", "arena", "github", "artificialanalysis")
ENV_NAMES = (
    "LEADERBOARD_GITHUB_REPOS",
    "LEADERBOARD_GITHUB_TOKEN",
    "LEADERBOARD_ARTIFICIAL_ANALYSIS_API_KEY",
    "LEADERBOARD_REFRESH_TOKEN",
    *(f"LEADERBOARD_INTERVAL_MINUTES_{s.upper()}" for s in SOURCE_IDS),
)

_runtime = None


def _settings(env) -> Settings:
    values = {name: str(getattr(env, name, None) or "") for name in ENV_NAMES}
    return Settings.from_env({k: v for k, v in values.items() if v} | {"LEADERBOARD_SCHEDULER_ENABLED": "false"})


def _get_runtime(env):
    """Dựng một lần mỗi isolate: settings, sources (client fetch), store D1, FastAPI app và Leaderboards."""
    global _runtime
    if _runtime is None:
        settings = _settings(env)
        sources = build_sources(settings, FetchHttpClient(js_fetch))
        store = D1SnapshotStore(env.DB)
        _runtime = {
            "app": create_app(settings, sources=sources, store=store),
            "leaderboards": Leaderboards.create(sources, store, utc_now),
        }
    return _runtime


class Default(WorkerEntrypoint):
    async def fetch(self, request):
        return await asgi.fetch(_get_runtime(self.env)["app"], request.js_object, self.env)

    async def scheduled(self, controller, env, ctx):
        # Tham số `env` là None ở lần gọi scheduled đầu tiên của isolate (đã gặp khi chạy local); dùng self.env.
        lb = _get_runtime(self.env)["leaderboards"]
        await run_due(lb.sources, lb.runner, lb.store, utc_now())
