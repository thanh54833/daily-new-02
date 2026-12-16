# Template chuẩn cho AGENTS.md (root và subfolder), 2026

> Ngày tổng hợp: 2026-12-16
> Phương pháp: agent-reach (kênh `web`, `github`) đọc trực tiếp 5 nguồn, đối chiếu với `references/templates.md` của skill `writing-for-agents` trong repo.
> **Giới hạn:** "chuẩn" ở đây là điểm chung của các nguồn dưới đây, không có một đặc tả bắt buộc nào ngoài việc "file tên `AGENTS.md`, agent đọc file gần nhất". Chưa đọc hết bài GitHub (đọc ~6.500/11.000 ký tự, phần còn lại là sáu agent mẫu) và chỉ thấy tiêu đề đề xuất v1.1 ở `agentsmd/agents.md#135`. Chưa thử template trên Codex/Cursor thật; chỉ Claude Code được xác nhận qua skill trong repo.

## 1. Nguồn và phần mỗi nguồn dùng được

| Nguồn | Loại | Rút ra |
|---|---|---|
| [agents.md](https://agents.md/) và repo `agentsmd/agents.md` | Đặc tả mở, cộng đồng (site ghi hơn 60k dự án dùng) | Là "README cho agent"; file ở root; monorepo thì đặt thêm file trong từng package, **file gần nhất thắng**. Các mục gợi ý: overview, build/test, code style, testing, security, PR |
| [GitHub Blog: 2.500+ repo](https://blog.github.com/ai-and-ml/github-copilot/how-to-write-a-great-agents-md-lessons-from-over-2500-repositories/) (19/11/2025) | Phân tích thực nghiệm của GitHub | Lệnh đặt sớm kèm cờ; một đoạn code mẫu hơn ba đoạn mô tả; ranh giới ba tầng; nêu stack có phiên bản; **sáu vùng**: commands, testing, project structure, code style, git workflow, boundaries |
| [Codex: AGENTS.md](https://learn.chatgpt.com/docs/agent-configuration/agents-md) | Tài liệu OpenAI | Nối file từ root xuống thư mục hiện tại, **mỗi thư mục một file**, file gần hơn đứng sau nên ghi đè; trần **32 KiB** tổng (`project_doc_max_bytes`); có `AGENTS.override.md` |
| [Instructions Hygiene](https://devblogs.microsoft.com/dotnet/instructions-hygiene-what-frontier-models-still-need-you-to-say/) (.NET Blog, 08/2026) | Chính thức Microsoft | Giữ "tập nhỏ nhất, tín hiệu cao"; năm loại nên ghi: sự thật không hiển nhiên, đường ngắn nhất để validate, lựa chọn mà code không phân xử được, ràng buộc đắt giá, nơi chứa nguồn sự thật |
| [Best practices for Claude Code](https://code.claude.com/docs/en/best-practices) | Chính thức Anthropic | CLAUDE.md ngắn, chỉ thứ không suy ra được từ code; scope luật theo thư mục; lệnh chạy check là dòng giá trị nhất |

## 2. Hai trường phái và cách dung hòa

- **GitHub** khuyên phủ đủ sáu vùng, nhiều ví dụ code, ranh giới rõ.
- **Microsoft và Anthropic** khuyên ngược lại: đừng ghi gì agent tự suy ra được, vì mỗi dòng tốn chú ý ở mọi tác vụ.

Cách dung hòa dùng trong template dưới đây: **giữ sáu vùng làm khung tiêu đề, nhưng chỉ điền dòng qua được bộ lọc "agent có tự suy ra được từ code không?"**. Một vùng không có dòng nào đạt thì bỏ vùng đó. Ví dụ code chỉ thêm khi mẫu đó **không có sẵn** trong repo để agent bắt chước; còn nếu có file mẫu thì trỏ tới file đó.

## 3. Quy tắc chung (mọi cấp)

1. **Lệnh đặt sớm, có cờ, đã chạy thử.** Lệnh chưa chạy thì ghi rõ "đọc từ config, chưa chạy" ở report, không ở file.
2. **Đích cần đạt, không phải danh sách cấm.** Giữ lệnh cấm chỉ cho ranh giới cứng, và kèm việc cần làm thay thế.
3. **Điều kiện kiểm được** ("`make verify` xanh"), không "clean code".
4. **Một nguồn sự thật**: trỏ tới `package.json`, `Makefile`, `DESIGN.md`, spec; không chép lại.
5. **Bắt được bằng máy thì để máy bắt** (ruff, oxlint, tsc), không viết thành prose.
6. **Không timestamp, SHA, "trước đây…", `TODO`.**
7. **Kích thước:** root ≤150 dòng (mục tiêu ~100); file lồng ≤80 (mục tiêu 30–60); cả chuỗi root→lá ≤16 KiB, để còn xa mức 32 KiB của Codex. (Hai con số đầu lấy từ skill trong repo, không phải từ nguồn bên ngoài.)
8. **Mỗi file lồng phải qua "delta test"**: có ≥5 dòng mà cha không có. Không đủ thì gộp lên cha.
9. **Luật phải đúng ở mọi nơi → đặt ở root**, vì Codex nối từ root xuống và một luật chỉ nằm ở file lồng sẽ không thấy khi phiên bắt đầu từ root.

## 4. Template root

```markdown
# <tên repo>

<Một câu: repo làm gì, stack chính kèm phiên bản.>

## Map
| Path | Chứa gì |
|---|---|
| `<thư mục>` | <một câu>; xem `<thư mục>/AGENTS.md` nếu có |

## Commands
- Verify trước khi báo xong: `<lệnh gộp>` (khớp CI `.github/workflows/<file>`)
- Một app: `<lệnh>`; chạy một test: `<lệnh>`
- Chạy dev: `<lệnh>` (cổng, biến môi trường cần có)

## Workflow
<Thứ tự làm một tính năng/sửa lỗi của team; nơi lưu spec, plan.>
- <Điều kiện "xong": lệnh nào xanh, bằng chứng nào cần dẫn.>

## Boundaries
- Luôn làm: <việc>
- Hỏi trước: <việc>
- Không làm: <việc đắt giá + cách làm thay thế>

## Conventions
- <Quyết định không thấy trong code; nơi chứa nguồn sự thật.>

## Gotchas
- <Chỗ code gây hiểu nhầm, ràng buộc ẩn, thứ trông như không dùng nhưng đang dùng.>
```

Ánh xạ sang sáu vùng của GitHub: Commands, Workflow (testing + git), Map (project structure), Conventions (code style, chỉ phần máy không bắt), Boundaries.

## 5. Template subfolder

```markdown
# <đường dẫn hoặc tên package>

<Một câu: thư mục này làm gì và khác cha ở điểm nào.>

- Verify: `<lệnh riêng của thư mục>` (chạy trong `<cwd>`)
- Cấu trúc: `<đường dẫn con>` = <vai trò>
- <Quy ước chỉ đúng trong thư mục này, dạng việc cần làm>
- <Cách thêm một đơn vị mới (nguồn, component, endpoint): file nào, đăng ký ở đâu>

## Boundaries
- <Không sửa file sinh ra / thư mục vendor / dữ liệu; cách đúng để đổi>

## Gotchas
- <Chỉ những gì thư mục này có>
```

Điều kiện để tạo: thư mục là ranh giới module (có `package.json`/`pyproject.toml`/`Makefile` riêng) **và** qua delta test. Không lặp lại cha.

## 6. Interop (Claude Code)

- Claude Code mặc định đọc `CLAUDE.md`, không phải `AGENTS.md`. Khi root đã có `CLAUDE.md`, **mỗi thư mục có `AGENTS.md` lồng cần thêm `CLAUDE.md` chỉ chứa `@AGENTS.md`**, nếu không file lồng không được nạp theo yêu cầu. (Theo `references/interop.md` của skill, trích từ tài liệu Claude Code ngày 2026-12-16; xác nhận bằng `/memory`.)
- Chỉ giữ một bản nội dung: `AGENTS.md` là canonical, `CLAUDE.md` là shim.
- Codex: một file mỗi thư mục, dùng `AGENTS.override.md` khi cần ghi đè tạm mà không sửa file chung.

## 7. Áp dụng vào repo này

Repo đã theo đúng khung này: root có Map/Commands/Design/Workflow/Conventions/Gotchas, hai file lồng (`apps/api`, `apps/web`) đều qua điểm placement. Phần chưa khớp với template:

| Mục | Hiện trạng | Đề xuất |
|---|---|---|
| Boundaries ba tầng (luôn/hỏi/không) | Chưa có mục riêng; ràng buộc rải rác ở Conventions | Thêm mục `Boundaries` ở root với 3–5 dòng thật (secret, `*.db`, hợp đồng JSON, spec Cloudflare) |
| Shim cho `apps/api` | Đã tạo `apps/api/CLAUDE.md`, chưa commit | Commit cùng bản đề xuất `*.proposed` |
| Ví dụ code | Không có | Không cần: mẫu đã có sẵn trong code (`useLeaderboards.ts`, `tests/test_endpoints.py`); trỏ tới file đó |

Chưa áp dụng vào `AGENTS.md.proposed`; cần bạn quyết có thêm mục `Boundaries` hay không.
