# Nhật ký quyết định dự án daily-new

- [2026-12-15] Mục tiêu của daily-new: chưa xác định (TBD), chờ Thanh mô tả. (đã thay thế 2026-12-15)
- [2026-12-15] Stack của daily-new: chưa xác định (TBD). (đã thay thế 2026-12-15)
- [2026-12-15] Mục tiêu daily-new: web thu và xem metric; nguồn đầu là trang chủ OpenCode Data (`index.json`); nguồn khác thêm sau bằng adapter.
- [2026-12-15] Stack daily-new: ASP.NET Core trên .NET 10 trong `apps/api`, React 19 + Vite trong `apps/web`, SQLite file `apps/api/data/daily.db`, lưu snapshot JSON mỗi lần bấm Thu thập. (đã thay thế 2026-12-15)
- [2026-12-15] API daily-new target net11.0 vì máy chỉ có SDK 11.0.100; web React 19 + Vite trong `apps/web`; SQLite `apps/api/data/daily.db`; mỗi lần Thu thập lưu snapshot JSON của index.json.
- [2026-12-15] Repo được khởi tạo tại `/Users/phamthanh/Desktop/daily-new` với branch mặc định `main`.
- [2026-12-15] Thiết lập agent cho Cursor local: `AGENTS.md`, rules trong `.cursor/rules/`, skills trong `.cursor/skills/`, memory trong `.cursor/memory/`, MCP trong `.cursor/mcp.json`.
- [2026-12-15] Chuẩn chất lượng của dự án: TDD, coverage ≥ 96%, Playwright E2E, lint/type-check strict, CI chặn merge khi fail, review trước khi merge.
