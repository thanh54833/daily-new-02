# apps/api

FastAPI + SQLite (cục bộ) / Cloudflare Worker + D1 (production), Python ≥3.11 (ghim `.python-version`), quản lý bằng uv. Mọi lệnh chạy trong `apps/api`. Hành vi chi tiết: `docs/superpowers/specs/2026-12-16-leaderboard-hub-as-built.md`.

- Verify: `uv run ruff check`, `uv run ruff format --check`, `uv run pytest`. `filterwarnings = ["error"]` bật: sửa cảnh báo, đừng tắt.
- Chạy: `uv run uvicorn app.main:app --reload --port 5080`; OpenAPI UI ở `http://localhost:5080/docs`. Thêm dependency bằng `uv add`.
- Cấu trúc: `app/leaderboards` (lõi: models, store snapshot, runner, scheduler, endpoints), `app/sources/<nguồn>.py` (mỗi nguồn một parser), `app/problem.py` (lỗi trả ProblemDetails), `app/config.py` (đọc env).
- Nguồn mới: cài giao diện `LeaderboardSource` (`app/leaderboards/models.py`), đăng ký ở `build_sources` (`app/leaderboards/services.py`), thêm ghi nguồn vào `SourceCredits.tsx` ở web.
- `create_app(sources=..., store=..., clock=...)` cho phép test chèn bản giả; test không dùng mạng, không scheduler (`tests/conftest.py`, `tests/fakes.py`).
- Parser test dùng fixture ở `tests/fixtures`; site đổi giao diện thì chụp lại fixture. Thà báo lỗi ở thẻ còn hơn đoán số khi parse hỏng.
- `httpx.AsyncClient` dùng chung tạo từ `make_http_client`; không gọi mạng ở import time.

## Dữ liệu và secret
- DB tự tạo ở `apps/api/data/leaderboard.db` (hoặc `LEADERBOARD_DB_PATH`), không commit.
- Env: `LEADERBOARD_GITHUB_REPOS`, `LEADERBOARD_REFRESH_TOKEN`, `LEADERBOARD_GITHUB_TOKEN` (tuỳ chọn, thoát giới hạn 60 req/giờ), `LEADERBOARD_ARTIFICIAL_ANALYSIS_API_KEY` (không có thì nguồn tắt), `LEADERBOARD_SCHEDULER_ENABLED`, `LEADERBOARD_INTERVAL_MINUTES_<NGUỒN>`, `CORS_ORIGINS`.
- Làm mới tay: `curl -X POST -H "Authorization: Bearer $LEADERBOARD_REFRESH_TOKEN" localhost:5080/api/leaderboards/<sourceId>/refresh` (cần đặt `LEADERBOARD_REFRESH_TOKEN` khi chạy API, không đặt thì luôn 403; cách nhau 1 phút, trả 429 kèm `Retry-After`).

## Nguồn hiện có
OpenCode, OpenRouter, OpenRouter Apps (HTML `/apps`), skills.sh (HTML `www.skills.sh`; API JSON cần token Vercel nên không dùng; dòng gộp "+N more" bị bỏ), LMArena (dataset Hugging Face, CC BY 4.0, vì arena.ai bị Cloudflare chặn), GitHub stars, Artificial Analysis (bắt buộc ghi nguồn, chỉ dùng nội bộ).

## Gotchas
- Artificial Analysis chưa kiểm chứng live (cần key); parser dựng theo OpenAPI công bố nên lệch schema sẽ báo lỗi ở thẻ.
- Chưa có: tin tức, đổi hạng/xu hướng, tách nhóm "mức dùng" và "benchmark".

## Cloudflare Worker
- `entry.py` (gốc `apps/api`) là Worker: `fetch` chuyển FastAPI qua ASGI (`/api/*`), `scheduled` chạy `run_due` (`app/leaderboards/tick.py`) theo cron `0 */12 * * *` UTC. Chỉ nối dây runtime (env, D1, fetch); logic ở `app/`, test bằng CPython với `tests/fake_d1.py`.
- Store: `SnapshotStore` (`store_protocol.py`) có `SqliteSnapshotStore` (dev/test) và `D1SnapshotStore` (Worker); schema ở `migrations/0001_init.sql` dùng chung. Lease (chống chạy trùng nguồn) và cooldown refresh nằm trong store. D1 không nhận `None` khi bind: cột NULL ghi NULL trong câu SQL; tối đa 100 tham số mỗi câu.
- HTTP trên Worker: `httpx` không chạy được trên Pyodide, dùng `app/http_client.py` (`FetchHttpClient` + `js_fetch`). Mọi nguồn chỉ dùng `get`, `status_code`, `text`, `is_success`, `raise_for_status`.
- Chu kỳ nguồn trên Worker = 720 phút (`vars` trong `wrangler.jsonc`), stale sau 24h; cron 12h nên mặc định 3h/6h sẽ làm thẻ stale.
- Refresh: `POST /api/leaderboards/<sourceId>/refresh` cần `Authorization: Bearer <LEADERBOARD_REFRESH_TOKEN>`; không cấu hình secret thì luôn 403. Secret đặt một lần bằng `wrangler secret put` (chủ repo tự làm, không commit).
- **Luôn deploy/chạy qua stage**: wrangler đẩy mọi `.py` dưới thư mục module gốc (kể cả `.venv`, `.venv-workers`). `scripts/stage-worker.sh <dest>` dựng `<dest>/api/worker/{entry.py,app}` + `<dest>/web/dist`; rồi `cd <dest>/api && uv sync --locked && uv run pywrangler dev|deploy`. `make dev-worker` làm sẵn việc này.
- `pywrangler` cần Node ≥ 22.19 (nvm: `v22.22.2`); runtime thực tế là Python 3.14 trên Pyodide. Import nặng (fastapi, bs4) phải ở cấp module trong `entry.py` để được snapshot; import trong hàm làm khởi động nguội bị cắt (lỗi 1101/1102).
- Khởi động nguội tốn ~1–1,5 giây CPU, request nóng vài ms (số đo ở `.vaults/reports/cloudflare-smoke-2026-12-16.md`).
