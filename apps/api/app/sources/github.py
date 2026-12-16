from __future__ import annotations

import json
from collections.abc import Sequence
from datetime import timedelta

import httpx

from app.leaderboards.models import BoardEntry, BoardInfo, BoardResult, SourceParseError

from ._util import is_number, is_str

BOARD_KEY = "github/stars"
MAX_DESCRIPTION = 140


def parse(repo_jsons: Sequence[str]) -> list[BoardEntry]:
    rows: list[tuple[str, float, dict[str, str]]] = []
    for text in repo_jsons:
        try:
            root = json.loads(text)
        except json.JSONDecodeError as ex:
            raise SourceParseError("GitHub: phản hồi không phải JSON hợp lệ") from ex
        if not isinstance(root, dict) or not is_number(root.get("stargazers_count")) or not is_str(root.get("full_name")):
            raise SourceParseError("GitHub: phản hồi repo thiếu full_name/stargazers_count")
        extra: dict[str, str] = {}
        if is_str(root.get("html_url")):
            extra["url"] = root["html_url"]
        if is_str(root.get("language")):
            extra["language"] = root["language"]
        if is_str(root.get("description")):
            extra["description"] = root["description"][:MAX_DESCRIPTION]
        rows.append((root["full_name"], float(root["stargazers_count"]), extra))
    rows.sort(key=lambda r: r[1], reverse=True)
    return [BoardEntry(i + 1, name, stars, "stars", extra) for i, (name, stars, extra) in enumerate(rows)]


class GitHubStarsSource:
    """Xếp hạng các repo đang theo dõi theo số sao GitHub."""

    id = "github"
    display_name = "GitHub"

    def __init__(
        self, http: httpx.AsyncClient, repos: Sequence[str], token: str | None, interval: timedelta | None = None
    ) -> None:
        self._http = http
        self._repos = list(repos)
        self._token = token
        self.interval = interval or timedelta(hours=6)
        self.boards = [BoardInfo(BOARD_KEY, "Repo theo dõi, theo số sao")]

    async def fetch(self) -> list[BoardResult]:
        headers = {"Accept": "application/vnd.github+json", "X-GitHub-Api-Version": "2022-11-28"}
        if self._token and self._token.strip():
            headers["Authorization"] = f"Bearer {self._token}"
        bodies: list[str] = []
        for repo in self._repos:
            res = await self._http.get(f"https://api.github.com/repos/{repo}", headers=headers)
            if res.status_code == 404:
                raise SourceParseError(f"GitHub: không tìm thấy repo '{repo}' (kiểm tra LEADERBOARD_GITHUB_REPOS)")
            if res.status_code in (403, 429):
                raise SourceParseError(
                    "GitHub: hết quota API (60 request/giờ khi không có token); đặt biến môi trường LEADERBOARD_GITHUB_TOKEN"
                )
            res.raise_for_status()
            bodies.append(res.text)
        return [BoardResult(BOARD_KEY, parse(bodies))]
