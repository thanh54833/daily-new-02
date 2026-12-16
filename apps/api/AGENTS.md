# apps/api

FastAPI + SQLite, Python ≥3.11 (ghim `.python-version`), quản lý bằng uv. Mọi lệnh chạy trong `apps/api`. Hành vi chi tiết: `docs/superpowers/specs/2026-12-16-leaderboard-hub-as-built.md`.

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
