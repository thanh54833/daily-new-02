# apps

| App | Stack | Chạy |
|---|---|---|
| `api/` | .NET 10 LTS, Minimal API, ProblemDetails, OpenAPI, health checks | `cd api && dotnet run --project src/Api` → http://localhost:5080 |
| `web/` | React 19 + Vite + TypeScript strict, React Compiler, TanStack Query, Vitest | `cd web && npm i && npm run dev` → http://localhost:5173 (proxy `/api`) |

Test: `dotnet test` (api), `npm test` (web). Cấu trúc theo feature (`Features/` ở api, `src/features/` ở web).
Theo `.vaults/reports/dotnet-best-practices-2026.md` và `react-best-practices-2026.md`.
