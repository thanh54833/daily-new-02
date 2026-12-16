# Nối Superpowers và Impeccable vào AGENTS.md

Chỉ ghi vào `AGENTS.md` **thứ tự và nơi nối**; không giải thích lại từng skill (agent đã có mô tả skill). Chỉ thêm Superpowers khi team dùng nó (hỏi một lần nếu không phát hiện được); chỉ thêm Impeccable khi repo FE có `PRODUCT.md`/`DESIGN.md`/`.impeccable/`.

## Superpowers: giai đoạn → chỗ nối trong repo

| Giai đoạn (skill) | Nối với repo | Đặt ở |
|---|---|---|
| `brainstorming` | nơi lưu spec `docs/superpowers/specs/`; với UI: nêu mode và state (loading/empty/error/disabled), đọc surface brief | root, mục Workflow |
| `using-git-worktrees` | việc song song hoặc rủi ro cao làm trong worktree riêng | root, một dòng |
| `writing-plans` | nơi lưu plan `docs/superpowers/plans/`; mỗi task nêu file đụng tới, lệnh verify; UI: component dùng lại + token | root |
| `executing-plans` / `subagent-driven-development` | thực thi plan theo task; mỗi task review trước khi sang task kế | root, một dòng |
| `test-driven-development` | **API:** test endpoint trước (fixture/giả lập, không mạng). **Web:** test hành vi + a11y trước. Chi tiết ở `.claude/rules/testing-*.md` | rules hoặc file lồng của app |
| `systematic-debugging` | lỗi/test hỏng: tìm nguyên nhân gốc trước khi sửa; ghi lệnh tái hiện ở Gotchas nếu lặp lại | root, một dòng |
| `verification-before-completion` | danh sách lệnh trong Commands; dẫn lệnh + output làm bằng chứng | root, Commands |
| `requesting-code-review` | trước review: lệnh verify xanh; UI: `design:check` + screenshot 2 viewport + `/impeccable critique` | root, Workflow |
| `receiving-code-review` | phản hồi review phải kiểm chứng trước khi sửa, không đồng ý hình thức | không cần ghi (skill đã đủ) |
| `finishing-a-development-branch` | quy ước nhánh mặc định, nhánh tích hợp, ai merge | root, Gotchas nếu nhánh mặc định không phải `main` |
| `dispatching-parallel-agents` | việc độc lập (vd api và web không chung state) | không cần ghi |

Dòng nào mà skill đã nói đủ thì **không chép vào AGENTS.md**; chỉ ghi phần riêng của repo (đường dẫn, lệnh, nhánh).

## Impeccable: tình huống → lệnh

Tên lệnh lấy từ `.claude/skills/impeccable/scripts/command-metadata.json`; kiểm lại khi Impeccable đổi.

| Tình huống | Lệnh | Đặt ở |
|---|---|---|
| Đã có `PRODUCT.md`/`DESIGN.md` | Không chạy `init`; kiểm `.impeccable/surfaces/` có brief cho từng trang; token đổi từ lần `document` gần nhất thì chạy lại `/impeccable document` | report |
| Repo chưa có `PRODUCT.md`/`DESIGN.md` | `/impeccable init`, rồi `/impeccable document` (báo user chạy, skill này không tự viết hai file đó) | report |
| Trang mới | `/impeccable shape` → brief `.impeccable/surfaces/<route>.md`; có thể `craft` để dựng | root, Design |
| Đổi token hoặc thị giác đã duyệt | `/impeccable document` | root, Design |
| Cùng một mẫu UI xuất hiện từ 3 nơi | `/impeccable extract` | `packages/ui` hoặc app FE |
| Trước review | `npx impeccable detect <src>` (máy), `/impeccable critique` (UX), `/impeccable audit` (a11y/perf) | root, Workflow |
| Hoàn thiện cuối | `/impeccable polish`; trạng thái lỗi/biên: `/impeccable harden`; responsive: `/impeccable adapt` | root, một dòng |
| Chỉnh có hướng | `layout`, `typeset`, `colorize`, `clarify`, `animate`, `optimize`, `quieter`, `bolder`, `distill`, `delight` | không cần ghi |

Quy tắc:
- `npx impeccable detect <thư mục>` chỉ quét regex khi không có trang chạy; ghi rõ là mức tối thiểu, đầy đủ khi trỏ vào dev server (`npx impeccable detect http://localhost:<cổng>`). Đổi `npx` thành `pnpm dlx`/`bunx` theo quy ước của repo.
- Nếu repo ghim `impeccable` ở devDependencies, ghi script (vd `design:check`) thay vì `npx` trần.
- Hook của Impeccable ở `.claude/settings.local.json` là cấu hình cá nhân của người cài; không ghi nó thành nguồn sự thật trong AGENTS.md.
- Luật thiết kế ở `DESIGN.md`; AGENTS.md chỉ trỏ và nói cách enforce.

## Thứ tự một tính năng UI (mẫu)

brainstorming (surface brief, mode, state) → writing-plans (component dùng lại, token, đủ state) → test-driven-development (hành vi + a11y trước) → code → `design:check` + screenshot mobile/desktop + `/impeccable critique` → verification-before-completion (lệnh verify) → requesting-code-review.

## Thứ tự một thay đổi API (mẫu)

brainstorming (spec, hợp đồng JSON) → writing-plans → test endpoint đỏ (fixture/giả lập) → cài slice → verify API xanh + test hợp đồng với web → requesting-code-review.
