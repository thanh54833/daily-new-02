from __future__ import annotations

from collections.abc import Callable, Sequence
from dataclasses import dataclass
from datetime import UTC, datetime

import httpx

from app.config import Settings
from app.sources.arena import ArenaSource
from app.sources.artificial_analysis import ArtificialAnalysisSource
from app.sources.github import GitHubStarsSource
from app.sources.opencode import OpenCodeSource
from app.sources.openrouter import OpenRouterSource
from app.sources.openrouter_apps import OpenRouterAppsSource
from app.sources.skills_sh import SkillsShSource

from .cooldown import RefreshCooldown
from .models import LeaderboardSource
from .runner import IngestionRunner
from .scheduler import LeaderboardScheduler
from .store_protocol import SnapshotStore


def utc_now() -> datetime:
    return datetime.now(UTC)


def make_http_client() -> httpx.AsyncClient:
    return httpx.AsyncClient(timeout=30.0, follow_redirects=True, headers={"User-Agent": "daily-new-leaderboard/1.0"})


def build_sources(settings: Settings, http: httpx.AsyncClient) -> list[LeaderboardSource]:
    iv = settings.intervals.get
    sources: list[LeaderboardSource] = [
        OpenCodeSource(http, iv("opencode")),
        OpenRouterSource(http, iv("openrouter")),
        ArenaSource(http, iv("arena")),
        SkillsShSource(http, iv("skillssh")),
        OpenRouterAppsSource(http, iv("openrouterapps")),
    ]
    if settings.github_repos:
        sources.append(GitHubStarsSource(http, settings.github_repos, settings.github_token, iv("github")))
    # Artificial Analysis: chỉ bật khi có API key (miễn phí, tạo trên Insights Platform).
    if settings.artificial_analysis_api_key:
        sources.append(ArtificialAnalysisSource(http, settings.artificial_analysis_api_key, iv("artificialanalysis")))
    return sources


@dataclass
class Leaderboards:
    sources: Sequence[LeaderboardSource]
    store: SnapshotStore
    runner: IngestionRunner
    cooldown: RefreshCooldown
    scheduler: LeaderboardScheduler
    clock: Callable[[], datetime]

    @classmethod
    def create(
        cls, sources: Sequence[LeaderboardSource], store: SnapshotStore, clock: Callable[[], datetime] = utc_now
    ) -> Leaderboards:
        runner = IngestionRunner(store, clock)
        return cls(
            sources, store, runner, RefreshCooldown(store, clock), LeaderboardScheduler(sources, runner, store, clock), clock
        )
