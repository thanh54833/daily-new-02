from datetime import timedelta

from app.config import DEFAULT_GITHUB_REPOS, Settings


def test_defaults():
    s = Settings.from_env({})
    assert s.scheduler_enabled
    assert s.github_repos == DEFAULT_GITHUB_REPOS
    assert s.github_token is None and s.artificial_analysis_api_key is None


def test_env_overrides():
    s = Settings.from_env(
        {
            "LEADERBOARD_SCHEDULER_ENABLED": "false",
            "LEADERBOARD_GITHUB_REPOS": "a/b, c/d",
            "LEADERBOARD_INTERVAL_MINUTES_OPENCODE": "30",
            "LEADERBOARD_INTERVAL_MINUTES_ARENA": "0",
            "LEADERBOARD_ARTIFICIAL_ANALYSIS_API_KEY": "k",
        }
    )
    assert not s.scheduler_enabled
    assert s.github_repos == ("a/b", "c/d")
    assert s.intervals == {"opencode": timedelta(minutes=30)}
    assert s.artificial_analysis_api_key == "k"


def test_refresh_token_from_env_and_empty_means_none():
    assert Settings.from_env({"LEADERBOARD_REFRESH_TOKEN": "abc"}).refresh_token == "abc"
    assert Settings.from_env({"LEADERBOARD_REFRESH_TOKEN": ""}).refresh_token is None
    assert Settings.from_env({}).refresh_token is None
