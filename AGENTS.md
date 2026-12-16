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
| `docs/superpowers/` | Spec (`specs/`) và plan (`plans/`) của từng feature |
| `.vaults/reports` | Báo cáo best practice làm cơ sở cho quy ước; workflow agent: `agent-workflow-current-stack-2026.md` |
| `Makefile` | `make dev`, `make verify`, `make kills`, `make pc` (= `git add -A` + commit + push) |

## Commands
- **`make verify`** chạy mọi check của cả hai app (CI chạy đúng các lệnh này). `make verify-api` / `make verify-web` chạy riêng.
- API (trong `apps/api`): `uv run ruff check`, `uv run pytest`.
- Web (trong `apps/web`): `npm run lint`, `npm test`, `npm run build`, `npm run design:check` (impeccable ghim ở devDependencies; chỉ quét regex nên là mức tối thiểu, không thay screenshot).
- Báo xong chỉ khi lệnh verify của app đã sửa chạy xanh và đã đọc output; dẫn lệnh và kết quả làm bằng chứng.
- Design check đầy đủ: `npx impeccable detect http://localhost:5173` khi dev server chạy.
- `make dev` chạy API (cổng 5080) + web (5173, proxy `/api`); đổi cổng: `API_PORT`/`WEB_PORT`, bỏ khoá Vite: `VITE_FLAGS=--bypass-lock`. `make kills` dừng tiến trình trên các cổng dev.

## Design
- Trước mọi thay đổi UI, đọc `PRODUCT.md` và `DESIGN.md`.
- Sau khi đổi token hoặc thị giác đã duyệt, chạy `/impeccable document`.
- Trang mới cần brief trước khi code (`/impeccable shape`, lưu ở `.impeccable/surfaces/`).

## Feature workflow (Superpowers)
brainstorming → writing-plans → test-driven-development → verification-before-completion → requesting-code-review. Spec lưu ở `docs/superpowers/specs/`, plan ở `docs/superpowers/plans/`. Việc nhiều bước: vào plan mode trước khi code.
- UI: brainstorming nêu mode và state (loading/empty/error/disabled); plan nêu component dùng lại và token; test hành vi + a11y trước; trước review chạy design check, screenshot mobile + desktop, `/impeccable critique`.
- API: viết test endpoint (`TestClient`, nguồn giả) trước, rồi mới thêm slice.
- Review bằng agent không thấy cuộc trò chuyện (`/code-review`), không tự duyệt diff của chính mình.

## Hợp đồng API ↔ web
- Hình JSON của `/api/leaderboards` là hợp đồng: schema ở `apps/api/app/leaderboards/schemas.py`, kiểu TS ở `apps/web/src/features/leaderboards/useLeaderboards.ts`, test `test_card_json_shape_matches_web_contract`. Đổi một phía phải đổi cả hai và cập nhật test.

## Conventions
- Secret ở biến môi trường (xem `apps/api/app/config.py`), không commit; `*.db` đã gitignore.
- Chỉ ghi vào file này những gì agent không tự suy ra được từ code. Lệnh nào ghi ở đây phải đã chạy thử.

## Gotchas
- Spec migration sang Cloudflare (`docs/superpowers/specs/2026-12-16-fastapi-cloudflare-migration-design.md`) còn các cổng quyết định mở: phần deploy chưa làm, API hiện chạy local với SQLite. Đừng thêm code theo Workers/D1 khi chưa có plan được duyệt.
- API .NET cũ đã bị xoá; nếu gặp tham chiếu `dotnet`, `Directory.Packages.props`, `ApiFactory` trong docs cũ thì đó là tàn dư.
