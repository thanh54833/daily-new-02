"""Cấu hình đọc từ biến môi trường (secret không commit; đặt trong shell hoặc .env do bạn tự nạp)."""

from __future__ import annotations

import os
from dataclasses import dataclass, field
from datetime import timedelta
from pathlib import Path

DEFAULT_GITHUB_REPOS = (
    "ollama/ollama",
    "ggml-org/llama.cpp",
    "vllm-project/vllm",
    "huggingface/transformers",
    "langchain-ai/langchain",
    "sst/opencode",
    "anthropics/claude-code",
)
DEFAULT_DB_PATH = Path(__file__).resolve().parent.parent / "data" / "leaderboard.db"


@dataclass(frozen=True)
class Settings:
    db_path: str = str(DEFAULT_DB_PATH)
    scheduler_enabled: bool = True
    github_repos: tuple[str, ...] = DEFAULT_GITHUB_REPOS
    github_token: str | None = None
    refresh_token: str | None = None  # bearer cho POST refresh; không đặt thì refresh luôn 403
    artificial_analysis_api_key: str | None = None
    cors_origins: tuple[str, ...] = ("http://localhost:5173",)
    intervals: dict[str, timedelta] = field(default_factory=dict)

    @classmethod
    def from_env(cls, env: dict[str, str] | None = None) -> Settings:
        e = os.environ if env is None else env

        def csv(name: str, default: tuple[str, ...]) -> tuple[str, ...]:
            raw = e.get(name)
            if raw is None:
                return default
            return tuple(x.strip() for x in raw.split(",") if x.strip())

        intervals: dict[str, timedelta] = {}
        prefix = "LEADERBOARD_INTERVAL_MINUTES_"
        for key, val in e.items():
            if key.startswith(prefix) and val.strip().isdigit() and int(val) > 0:
                intervals[key[len(prefix) :].lower()] = timedelta(minutes=int(val))

        return cls(
            db_path=e.get("LEADERBOARD_DB_PATH") or str(DEFAULT_DB_PATH),
            scheduler_enabled=e.get("LEADERBOARD_SCHEDULER_ENABLED", "true").lower() != "false",
            github_repos=csv("LEADERBOARD_GITHUB_REPOS", DEFAULT_GITHUB_REPOS),
            github_token=e.get("LEADERBOARD_GITHUB_TOKEN") or None,
            refresh_token=e.get("LEADERBOARD_REFRESH_TOKEN") or None,
            artificial_analysis_api_key=e.get("LEADERBOARD_ARTIFICIAL_ANALYSIS_API_KEY") or None,
            cors_origins=csv("CORS_ORIGINS", ("http://localhost:5173",)),
            intervals=intervals,
        )
