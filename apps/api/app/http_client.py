"""Client HTTP tối thiểu cho Cloudflare Workers: httpx không chạy trên Pyodide ("SSL is not supported").

Cùng bề mặt mà các nguồn dùng: `get(url, headers=...)` trả kết quả có `status_code`, `text`, `is_success`, `raise_for_status()`.
"""

from __future__ import annotations

from collections.abc import Awaitable, Callable
from dataclasses import dataclass

DEFAULT_USER_AGENT = "daily-new-leaderboard/1.0"

# (url, headers, timeout giây) -> (status, body)
Fetcher = Callable[[str, dict[str, str], float], Awaitable[tuple[int, str]]]


class HttpStatusError(RuntimeError):
    pass


@dataclass(frozen=True)
class FetchResponse:
    url: str
    status_code: int
    text: str

    @property
    def is_success(self) -> bool:
        return 200 <= self.status_code < 300

    def raise_for_status(self) -> None:
        if not self.is_success:
            raise HttpStatusError(f"HTTP {self.status_code} cho {self.url}")


class FetchHttpClient:
    def __init__(self, fetcher: Fetcher, timeout: float = 30.0) -> None:
        self._fetcher = fetcher
        self._timeout = timeout

    async def get(self, url: str, headers: dict[str, str] | None = None) -> FetchResponse:
        merged = {"User-Agent": DEFAULT_USER_AGENT, **(headers or {})}
        status, text = await self._fetcher(url, merged, self._timeout)
        return FetchResponse(url, status, text)

    async def aclose(self) -> None:
        return None


async def js_fetch(url: str, headers: dict[str, str], timeout_s: float) -> tuple[int, str]:
    """Fetcher thật trên Workers (gọi `fetch` của JS, theo redirect, huỷ sau `timeout_s` giây). Chỉ chạy trong runtime Workers."""
    from js import AbortSignal, Object, fetch
    from pyodide.ffi import to_js

    init = to_js(
        {"headers": headers, "redirect": "follow", "signal": AbortSignal.timeout(int(timeout_s * 1000))},
        dict_converter=Object.fromEntries,
    )
    resp = await fetch(url, init)
    return int(resp.status), str(await resp.text())
