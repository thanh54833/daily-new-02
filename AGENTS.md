# daily-new

Monorepo: FastAPI (`apps/api`, Python/uv) + React 19/Vite SPA (`apps/web`). Trang leaderboard là tính năng đầu tiên; feature thêm dần.

## Map
| Path | Chứa gì |
|---|---|
| `apps/api` | API FastAPI; xem `apps/api/AGENTS.md` |
| `apps/web` | SPA React theo feature (`src/features/<feature>`); xem `apps/web/AGENTS.md` |
| `.impeccable/surfaces/` | Brief giao diện từng trang (hiện có `leaderboards.md`) |
| `PRODUCT.md` | Impeccable: người dùng, mục đích, ràng buộc sản phẩm |
| `DESIGN.md` | Impeccable: token màu/typography và luật thiết kế |
| `docs/superpowers/specs/`, `docs/superpowers/plans/` | Spec và plan từng feature. Hiện trạng leaderboard: `docs/superpowers/specs/2026-12-16-leaderboard-hub-as-built.md` |
| `.vaults/reports/` | Báo cáo best practice làm cơ sở cho quy ước; workflow agent: `.vaults/reports/agent-workflow-current-stack-2026.md` |
| `.github/workflows/` | `ci.yml` (chạy đúng các lệnh của `make verify`), `zizmor.yml` (lint workflow) và các workflow khác; `.github/dependabot.yml`. Danh sách, secret và cách sửa: `.github/AGENTS.md` |
| `Makefile` | `make dev`, `make dev-worker`, `make verify`, `make kills`, `make pc` (= `git add -A` + commit + push) |

## Commands
- **`make verify`** chạy mọi check của cả hai app; `make verify-api` / `make verify-web` chạy riêng.
- API (trong `apps/api`): `uv run ruff check`, `uv run ruff format --check`, `uv run pytest`.
- Web (trong `apps/web`): `npm run lint`, `npm test`, `npm run build`, `npm run design:check` (quét regex, mức tối thiểu, không thay screenshot).
- Báo xong chỉ khi lệnh verify của app đã sửa chạy xanh và đã đọc output; dẫn lệnh và kết quả làm bằng chứng.
- Docker: `docker compose up --build` chạy API (5080) và web (8080); CI kiểm bằng workflow `test-docker-compose`. Dev hằng ngày vẫn dùng `make dev`.
- Hook pre-commit (ruff, oxlint, typos, kiểm file): `uvx prek run --all-files`; CI chạy workflow `pre-commit`.
- Design check đầy đủ khi dev server chạy: `npx impeccable detect http://localhost:5173`.
- `make dev` chạy API (cổng 5080) + web (5173, Vite proxy tới API); đổi cổng: `API_PORT`/`WEB_PORT`, bỏ khoá Vite: `VITE_FLAGS=--bypass-lock`. `make kills` dừng tiến trình trên các cổng dev.
- `make dev-worker` chạy bản Cloudflare Worker cục bộ (web đã build + API + D1 miniflare, cổng 8787 hoặc `WORKER_PORT`); cần Node ≥ 22.19 và `npm run build` được chạy tự động. Đặt `LEADERBOARD_REFRESH_TOKEN` trong shell để dùng refresh. Dữ liệu D1 cục bộ mất mỗi lần chạy lại (stage dựng lại).
- Deploy Cloudflare: workflow `.github/workflows/deploy.yml` chạy khi push `main` (merge vào `main` = deploy thật); secrets GitHub `CLOUDFLARE_API_TOKEN`, `CLOUDFLARE_ACCOUNT_ID`; Worker secrets do chủ repo tự đặt (`LEADERBOARD_REFRESH_TOKEN`, `LEADERBOARD_GITHUB_TOKEN`). Chi tiết ở `apps/api/AGENTS.md`.
- Python ghim ở `apps/api/.python-version`, Node ở `apps/web/.nvmrc`; CI đọc đúng hai file này.

## Design
- Trước mọi thay đổi UI, đọc `PRODUCT.md` và `DESIGN.md`.
- Sau khi đổi token hoặc thị giác đã duyệt, chạy `/impeccable document`.
- Trang mới cần brief trước khi code (`/impeccable shape`, lưu ở `.impeccable/surfaces/`).

## Feature workflow (Superpowers)
brainstorming → writing-plans → test-driven-development → verification-before-completion → requesting-code-review. Việc nhiều bước: vào plan mode trước khi code.
- UI: brainstorming nêu mode và state (loading/empty/error/disabled); plan nêu component dùng lại và token; test hành vi + a11y trước; trước review chạy `npm run design:check`, screenshot mobile + desktop, `/impeccable critique`.
- API: viết test endpoint (`TestClient`, nguồn giả) trước, rồi mới thêm slice.
- Review bằng agent không thấy cuộc trò chuyện (skill `code-review`), không tự duyệt diff của chính mình.

## Hợp đồng API ↔ web
- Hình JSON của danh sách leaderboard là hợp đồng: schema ở `apps/api/app/leaderboards/schemas.py`, kiểu TS ở `apps/web/src/features/leaderboards/useLeaderboards.ts`, test `test_card_json_shape_matches_web_contract`. Đổi một phía phải đổi cả hai và cập nhật test.

## Conventions
- Secret ở biến môi trường (tên trong `apps/api/app/config.py`), không commit; `*.db` đã gitignore.
- Hook ở `.claude/settings.json` tự chạy `ruff format` sau mỗi lần sửa file Python.
- Chỉ ghi vào AGENTS.md những gì agent không tự suy ra được từ code; lệnh phải có nguồn trong `Makefile`, `package.json`, `pyproject.toml` hoặc CI.

## Gotchas
- Nhánh mặc định là `main` và là đích của PR (kể cả PR Dependabot). CI chạy khi push ở mọi nhánh nên không cần PR để thấy kết quả.
- Cloudflare: spec `docs/superpowers/specs/2026-12-16-fastapi-cloudflare-migration-design.md`, plan `docs/superpowers/plans/2026-12-16-cloudflare-deploy.md`, số đo smoke ở `.vaults/reports/cloudflare-smoke-2026-12-16.md`. Code Worker/D1 đã có nhưng chưa deploy production (merge `main` mới deploy). Worker `daily-new-smoke` còn sót trên Cloudflare, xoá tay khi không cần.
- `.vaults/reports/dotnet-best-practices-2026.md` và `docs/superpowers/specs/2026-12-16-leaderboard-hub-design.md` mô tả stack .NET cũ; hiện trạng lấy từ spec as-built.
