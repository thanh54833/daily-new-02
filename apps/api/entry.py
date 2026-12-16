"""Worker smoke (bỏ đi): /probe chạy từng nguồn thật và báo kết quả + thời gian; còn lại chuyển FastAPI."""

import json
import time

import asgi
from workers import Response, WorkerEntrypoint

# Import ở cấp module để Cloudflare snapshot sau khi import lúc deploy (giảm CPU lúc khởi động nguội).
from app.config import Settings
from app.leaderboards.services import build_sources
from app.main import app


class _Res:
    def __init__(self, status_code: int, text: str) -> None:
        self.status_code = status_code
        self.text = text

    @property
    def is_success(self) -> bool:
        return 200 <= self.status_code < 300

    def raise_for_status(self) -> None:
        if not self.is_success:
            raise RuntimeError(f"HTTP {self.status_code}")


class _FetchClient:
    """Bản tạm cho smoke: bọc fetch của Workers (httpx không chạy được trên Pyodide: 'SSL is not supported')."""

    async def get(self, url: str, headers: dict | None = None, **_: object) -> _Res:
        from js import AbortSignal, Object, fetch
        from pyodide.ffi import to_js

        init = to_js(
            {
                "headers": headers or {"User-Agent": "daily-new-leaderboard/1.0"},
                "redirect": "follow",
                "signal": AbortSignal.timeout(30000),
            },
            dict_converter=Object.fromEntries,
        )
        resp = await fetch(url, init)
        return _Res(int(resp.status), str(await resp.text()))

    async def aclose(self) -> None:
        return None


def _heap_mb() -> int | None:
    try:
        import pyodide_js

        return int(pyodide_js._module.HEAPU8.byteLength / 1048576)
    except Exception:
        return None


async def probe(only: str | None = None) -> list[dict]:
    # Import trong hàm để lỗi import (httpx/bs4 trên Pyodide) hiện ra trong kết quả, không làm sập Worker.
    http = _FetchClient()
    out = []
    try:
        for source in build_sources(Settings.from_env({}), http):
            if only and source.id != only:
                continue
            t0 = time.perf_counter()
            try:
                boards = await source.fetch()
                out.append(
                    {
                        "source": source.id,
                        "ok": True,
                        "error": None,
                        "boards": len(boards),
                        "wall_ms": int((time.perf_counter() - t0) * 1000),
                    }
                )
            except Exception as ex:
                out.append(
                    {
                        "source": source.id,
                        "ok": False,
                        "error": f"{type(ex).__name__}: {ex}"[:300],
                        "boards": 0,
                        "wall_ms": int((time.perf_counter() - t0) * 1000),
                    }
                )
    finally:
        await http.aclose()
    return out


class Default(WorkerEntrypoint):
    async def fetch(self, request):
        if request.url.endswith("/hello"):
            return Response("ok")
        if "/probe" in request.url:
            only = request.url.split("only=")[1] if "only=" in request.url else None
            try:
                body = await probe(only)
            except Exception as ex:
                body = [{"source": "_setup", "ok": False, "error": f"{type(ex).__name__}: {ex}"[:300], "boards": 0, "wall_ms": 0}]
            return Response(json.dumps(body), headers={"content-type": "application/json"})
        return await asgi.fetch(app, request.js_object, self.env)
