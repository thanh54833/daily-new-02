# Workflow làm việc với coding agent cho stack hiện tại (FastAPI + React 19/Vite)

> Ngày tổng hợp: 2026-12-16
> Phương pháp: agent-reach (kênh `web`, `github`) đọc trực tiếp 6 nguồn, cộng search GitHub/web. Bổ sung cho các báo cáo có sẵn cùng thư mục, không lặp lại chúng.
> **Giới hạn:** Reddit và X chưa được thêm (`not_added`), nên **không có dữ liệu thảo luận cộng đồng dạng diễn đàn**; "cộng đồng" ở đây là repo GitHub, blog Microsoft/Anthropic và tài liệu chính thức. Chưa chạy thử workflow nào trên repo này. Số sao GitHub lấy từ kết quả tool tại thời điểm tra, không đối chiếu độc lập.

## 0. Phát hiện cần xử lý trước: `AGENTS.md` đã lỗi thời

Stack thực tế (kiểm tra `apps/api/pyproject.toml`, `Makefile`, spec migration):

| Lớp | Hiện tại |
|---|---|
| API | **FastAPI + uvicorn**, Python ≥3.11, quản lý bằng **uv**, lint **ruff**, test **pytest + pytest-asyncio** |
| Web | React 19 + Vite 8 + TanStack Query 5 + Vitest + oxlint + React Compiler |
| Hosting (đang thiết kế) | Cloudflare (Python Workers, D1, Cron) — chưa làm |

Nhưng `AGENTS.md` gốc vẫn nói ".NET 10 Minimal API", `dotnet test`, `Directory.Packages.props`, `ApiFactory`, cổng 5080 cho .NET. Agent đọc file này sẽ chạy sai lệnh verify. Theo Microsoft, "một lệnh sai được lặp lại tự tin còn tệ hơn không có lệnh" (nguồn 4). **Việc đầu tiên** là cập nhật `AGENTS.md`, và nên làm sau khi migration chốt.

## 1. Kết luận: mô hình cộng đồng và nguồn chính thức hội tụ

Bốn lớp, mỗi lớp có nguồn uy tín riêng:

1. **Process**: Superpowers (brainstorm → plan → TDD → verify → review).
2. **Instructions ngắn**: `AGENTS.md` chỉ giữ thứ agent không tự suy ra được.
3. **Check chạy được (pass/fail)** cho từng app, ép bằng hook thay vì nhờ agent nhớ.
4. **Mắt cho agent** ở UI: screenshot mobile + desktop, kèm skill thiết kế (Impeccable).

Repo này đã có lớp 1 và 4 và phần lớn lớp 2. Chỗ thiếu rõ nhất là lớp 3 (không hook, không CI) và việc `AGENTS.md` sai stack.

## 2. Nguồn và độ tin cậy

| # | Nguồn | Loại | Dùng cho |
|---|---|---|---|
| 1 | [Best practices for Claude Code](https://code.claude.com/docs/en/best-practices) | Tài liệu chính thức Anthropic | Check chạy được, CLAUDE.md ngắn, hooks, subagent |
| 2 | [obra/superpowers](https://github.com/obra/superpowers) | Repo cộng đồng lớn; có trong marketplace chính thức của Claude (`superpowers@claude-plugins-official`) | Vòng brainstorm → plan → TDD → subagent |
| 3 | [dotnet/skills](https://github.com/dotnet/skills) + [bài .NET Blog](https://devblogs.microsoft.com/dotnet/extend-your-coding-agent-with-dotnet-skills/) | Chính thức Microsoft (~6.5k sao) | Mẫu: skill được **đo bằng eval so với baseline** |
| 4 | [Instructions Hygiene](https://devblogs.microsoft.com/dotnet/instructions-hygiene-what-frontier-models-still-need-you-to-say/) (.NET Blog, 12/08/2026) | Chính thức Microsoft | Cái gì nên/không nên viết vào AGENTS.md |
| 5 | [TanStack Query: Testing](https://tanstack.com/query/latest/docs/framework/react/guides/testing) | Tài liệu chính thức | `QueryClient` mới mỗi test, `retry: false` |
| 6 | [Test Minimal API apps](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis/test-min-api) | Chính thức Microsoft | **Chỉ còn tham khảo ý tưởng** vì API đã sang Python |

Lưu ý: các skill .NET (dotnet/skills, Aaronontheweb/dotnet-skills ~1.3k sao) **không còn áp dụng** cho API hiện tại. Giữ lại làm mẫu cách viết và đo skill.

## 3. Workflow đề xuất

### 3.1 Vòng một feature

```
brainstorming (spec)  →  writing-plans (plan)  →  TDD  →  verify  →  review
docs/superpowers/specs      docs/superpowers/plans
```

Giữ như `AGENTS.md` đang quy định. Bổ sung theo tài liệu Anthropic (nguồn 1):

- **Plan mode trước, code sau** cho việc nhiều bước; đẩy công sức vào plan.
- **Cho agent một check pass/fail** và yêu cầu **bằng chứng** (lệnh + output), không nhận "tests pass" trơ trọi.
- **Review bằng agent không thấy cuộc trò chuyện** (`/code-review`): người viết không nên là người duy nhất đọc diff.

### 3.2 Check theo app (định nghĩa "xong")

| App | Lệnh | Ghi chú |
|---|---|---|
| `apps/api` | `uv run ruff check`, `uv run pytest` | `filterwarnings = ["error"]` đã bật, tốt |
| `apps/web` | `npm run lint`, `npm test`, `npm run build` | `build` chạy `tsc -b`, đã ghi ở `apps/web/AGENTS.md` |
| UI | `npx impeccable detect apps/web/src`, screenshot 2 viewport | Có sẵn Playwright MCP và `agent-browser` |

Một lệnh gom: thêm target `make verify` chạy cả ba. Theo nguồn 1, "dòng hữu ích nhất trong CLAUDE.md là lệnh chạy check".

### 3.3 Test theo lớp

- **API (pytest)**: giữ mẫu hiện tại: `tests/fixtures` + parser test + test endpoint dùng fake nguồn (không mạng, không scheduler). Fixture chụp lại khi site đổi giao diện.
- **Web (Vitest)**: query theo role/label; `QueryClient` mới mỗi test và `retry: false` (khớp chính xác nguồn 5, repo đã làm đúng). Mock `fetch` hoặc dùng MSW cho các case lỗi/loading/empty.
- **Hợp đồng JSON giữa API và web**: là điểm rủi ro lớn nhất khi migration (spec đã cảnh báo). Nên có **một test hợp đồng** so shape response với kiểu TS ở `useLeaderboards.ts`.

### 3.4 Ép quy tắc bằng hook (hiện chưa có)

Nguồn 1 phân biệt: lời dặn trong CLAUDE.md là *gợi ý*; hook mới là *bắt buộc*. Hai hook đáng làm, vì giá trị cao và rủi ro thấp:

1. `PostToolUse` (matcher `Edit|Write`): chạy `ruff format` cho `.py`, formatter/oxlint cho `apps/web`.
2. `Stop` hook: chạy `make verify`; thoát mã 2 nếu fail để agent quay lại sửa.

Cân nhắc kỹ hook 2: chạy cả web build mỗi lượt sẽ chậm. Có thể chỉ chạy phần thuộc app đã đổi.

### 3.5 CI (hiện `.github` rỗng)

Đã có báo cáo [github-actions-fastapi-react-2026.md](./github-actions-fastapi-react-2026.md). Tối thiểu: job `api` (uv + ruff + pytest) và job `web` (lint + test + build), chạy khi PR. Đây là lớp kiểm tra không phụ thuộc agent nhớ gì.

## 4. Quản lý instructions

Từ nguồn 1 và 4, thước đo cho mỗi dòng trong `AGENTS.md`: *agent có tự suy ra được từ code không?* Nếu có, bỏ.

Nên giữ: lệnh verify đã chạy thử, quyết định không thấy trong code (ví dụ "snapshot lỗi vẫn ghi nhưng thẻ hiện snapshot ok gần nhất"), ràng buộc đắt giá (hợp đồng JSON, secret qua user-secrets/env), nơi chứa nguồn sự thật (spec, DESIGN.md).

Nên bỏ hoặc chuyển: chi tiết lịch sử migration, mô tả file mà `ls` cho thấy, mọi thứ .NET sau khi xoá.

Hiện `AGENTS.md` dài và trộn nhiều tầng. Hướng của nguồn 1: **scope rule theo thư mục** (đã có `apps/web/AGENTS.md`; thêm `apps/api/AGENTS.md` cho Python), giữ file gốc ngắn. Báo cáo [nested-agents-md-ui-design-system-2026.md](./nested-agents-md-ui-design-system-2026.md) đã đi sâu phần này.

## 5. Skill: cái nào đáng cài

| Skill / plugin | Áp dụng? | Lý do |
|---|---|---|
| Superpowers | Đã dùng | Nền process |
| Impeccable | Đã dùng | Lớp thiết kế và audit UI |
| `agent-browser` / Playwright MCP | Có sẵn | Mắt cho agent ở UI |
| dotnet/skills, dotnet-skills | **Không** | API đã sang Python |
| Skill React/Vercel best-practices | Cân nhắc | Nhiều bản đóng gói lại từ `vercel-labs/agent-skills`; **nên lấy từ repo gốc**, không lấy bản repackage |
| Skill FastAPI/Python | Chưa khảo sát | Cần tìm riêng; không có dữ liệu trong lượt này |

Bài học đáng áp dụng từ Microsoft (nguồn 3): **đo skill bằng baseline không-skill**. "Mô hình mới có thể không còn cần thứ 3 tháng trước từng cần." Không cài thêm skill chỉ vì nhiều sao.

## 6. Thứ tự làm đề xuất

1. Sửa `AGENTS.md` cho đúng stack (hoặc chờ migration xong, nhưng không để quá lâu).
2. Thêm `apps/api/AGENTS.md` ngắn (lệnh uv/ruff/pytest, fixture, nguyên tắc "thà báo lỗi hơn đoán số").
3. Thêm `make verify`.
4. Thêm CI hai job.
5. Thêm hook `PostToolUse` format; sau đó mới cân nhắc `Stop` hook.
6. Thêm test hợp đồng JSON API ↔ web.

## 7. Chưa biết / cần kiểm chứng

- Chưa có dữ liệu cộng đồng dạng thảo luận (Reddit/X). Muốn có thì chạy `agent-reach add reddit` rồi thử lại.
- Chưa khảo sát skill/practice riêng cho **FastAPI + Cloudflare Python Workers**; báo cáo `fastapi-*` có sẵn cũng ghi là chỉ đọc đoạn trích.
- Chưa kiểm tra React 19 / Vite 8 / TypeScript 7 có hướng dẫn agent chính thức riêng hay không.
- Hiệu quả thực tế của hook `Stop` trên repo này chưa thử.
