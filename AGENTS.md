# daily-new

Monorepo: FastAPI (Python 3.11+, `apps/api`) + React 19/Vite SPA (`apps/web`), đang ở trạng thái template trống, feature thêm dần.

## Map
| Path | Chứa gì |
|---|---|
| `apps/api` | API FastAPI (`app/leaderboards` lõi, `app/sources/<nguồn>.py`), test pytest ở `apps/api/tests` |
| `apps/web` | SPA React theo feature (`src/features/<feature>`); xem `apps/web/AGENTS.md` |
| `.impeccable/surfaces/` | Brief giao diện từng trang (hiện có `leaderboards.md`) |
| `PRODUCT.md` | Impeccable: người dùng, mục đích, ràng buộc sản phẩm |
| `DESIGN.md` | Impeccable: token màu/typography và luật thiết kế |
| `.vaults/reports` | Báo cáo best practice (.NET cũ, React, Superpowers) làm cơ sở cho quy ước ở đây |
| `Makefile` | `make pc` = `git add -A` + commit + push |

## Commands
- API: `uv run uvicorn app.main:app --reload --port 5080`, verify bằng `uv run pytest` và `uv run ruff check .`; chạy trong `apps/api` (cần `uv`).
- Web: `npm run dev` (cổng 5173, proxy tới API ở cổng 5080); verify bằng `npm run lint`, `npm test`, `npm run build`; chạy trong `apps/web`.
- Báo xong chỉ khi các lệnh verify của app đã sửa chạy xanh và đã đọc output.
- Design check: `npx impeccable detect apps/web/src`.

## Leaderboards
- Nguồn là class có `id`, `display_name`, `interval`, `boards`, `fetch()` (Protocol `LeaderboardSource` ở `app/leaderboards/models.py`) trong `apps/api/app/sources/`, đăng ký ở `build_sources` (`app/leaderboards/services.py`); lõi/lưu snapshot ở `app/leaderboards`. Spec: `docs/superpowers/specs/2026-12-16-leaderboard-hub-design.md`.
- DB SQLite tự tạo ở `apps/api/data/leaderboard.db` (đổi bằng `LEADERBOARD_DB_PATH`) (gitignore `*.db`). Làm mới tay: `curl -X POST localhost:5080/api/leaderboards/<sourceId>/refresh` (chỉ localhost, cách nhau 1 phút).
- Test parser dùng fixture trong `apps/api/tests/fixtures`; site đổi giao diện thì chụp lại fixture. Test endpoint dùng `create_app(..., sources=[giả], store=SQLite :memory:)` với `Settings(scheduler_enabled=False)` (không scheduler, không mạng).
- Nguồn hiện có: OpenCode, OpenRouter, LMArena (dataset Hugging Face, CC BY 4.0, vì arena.ai bị Cloudflare chặn), GitHub stars (repo ở `LEADERBOARD_GITHUB_REPOS`, cách nhau dấu phẩy; token tuỳ chọn `LEADERBOARD_GITHUB_TOKEN` qua biến môi trường để thoát giới hạn 60 request/giờ), Artificial Analysis (chỉ bật khi có `LEADERBOARD_ARTIFICIAL_ANALYSIS_API_KEY` qua biến môi trường; key miễn phí tạo trên Insights Platform; bắt buộc ghi nguồn, chỉ dùng nội bộ). Ghi nguồn hiển thị ở `SourceCredits.tsx`, thêm nguồn mới nhớ thêm vào đó.
- Artificial Analysis chưa kiểm chứng live (cần key); parser dựng theo OpenAPI công bố nên lệch schema sẽ báo lỗi ở thẻ.
- Chưa có: tin tức, đổi hạng/xu hướng, tách nhóm "mức dùng" và "benchmark".
- `make dev` chạy API+web (đổi cổng: `API_PORT`/`WEB_PORT`, bỏ khoá Vite: `VITE_FLAGS=--bypass-lock`); `make kills` dừng tiến trình trên các cổng dev.

## Design
- Trước mọi thay đổi UI, đọc `PRODUCT.md` và `DESIGN.md`.
- Sau khi đổi token hoặc thị giác đã duyệt, chạy `/impeccable document`.

## Feature workflow (Superpowers)
brainstorming → writing-plans → test-driven-development → verification-before-completion → requesting-code-review. Spec lưu ở `docs/superpowers/specs/`, plan ở `docs/superpowers/plans/`.
- UI: brainstorming nêu mode và state (loading/empty/error/disabled); plan nêu component dùng lại và token; test hành vi + a11y trước; trước review chạy design check, screenshot mobile + desktop, `/impeccable critique`.
- API: viết test `WebApplicationFactory` cho endpoint trước, rồi mới thêm slice.

## Conventions
- API: mỗi feature một package trong `app/` có `endpoints.py` với `APIRouter`, gắn vào router `/api` ở `app/main.py`; chu kỳ nguồn đổi bằng `LEADERBOARD_INTERVAL_MINUTES_<ID>`, tắt scheduler bằng `LEADERBOARD_SCHEDULER_ENABLED=false`.
- API: dependency khai báo trong `apps/api/pyproject.toml` (lock `uv.lock`); pytest chạy với `filterwarnings = error`, nên sửa cảnh báo thay vì tắt; `ruff` phải sạch.
- API: truyền `CancellationToken`, lỗi trả ProblemDetails qua `GlobalExceptionHandler`.
- Secret ở biến môi trường, không commit.

## Gotchas
- Python tối thiểu 3.11; dùng `uv` (không cài vào Python hệ thống). Starlette `TestClient` cần `httpx2` (đã ở dev deps).
- Chưa có CI (`.github` rỗng) và chưa có `.impeccable/surfaces/`; trang mới cần brief trước khi code (`/impeccable shape`).
