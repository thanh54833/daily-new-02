# apps

| App | Stack | Chạy |
|---|---|---|
| `api/` | Python 3.11+, FastAPI, ProblemDetails, OpenAPI (`/docs`), SQLite | `cd api && uv run uvicorn app.main:app --reload --port 5080` |
| `web/` | React 19 + Vite + TypeScript strict, React Compiler, TanStack Query, Vitest | `cd web && npm i && npm run dev` → http://localhost:5173 (proxy `/api`) |

Test: `uv run pytest` (api), `npm test` (web). Cấu trúc theo feature (`app/leaderboards`, `app/sources` ở api, `src/features/` ở web).
Theo `.vaults/reports/` (.NET cũ, giờ chỉ còn React áp dụng) và `react-best-practices-2026.md`.
