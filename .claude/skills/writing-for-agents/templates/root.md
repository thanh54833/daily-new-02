# Template: root `AGENTS.md`

Ghi chú trong ngoặc `(chỉ khi ...)` là điều kiện cho bạn, bỏ khỏi file cuối cùng với cả dòng nếu không áp dụng. Giai đoạn Superpowers và lệnh Impeccable đầy đủ ở `references/native.md` của skill (file này không có trong repo đích, đừng trỏ tới nó). Điền từ bằng chứng của repo; xóa dòng và cả mục (heading) không áp dụng; không để placeholder trong file cuối. Root ≤150 dòng. Chi tiết theo app nằm ở file lồng (`api.md`, `web.md`), testing ở `testing.md`.

```markdown
# <repo name>

<Một câu: repo làm gì + stack chính kèm phiên bản.>

## Map
| Path | Chứa gì |
|---|---|
| `<apps/api>` | <vai trò>; xem `<apps/api>/AGENTS.md` |
| `<apps/web>` | <vai trò>; xem `<apps/web>/AGENTS.md` |
| `.impeccable/surfaces/` | Brief giao diện từng trang (chỉ khi FE dùng Impeccable) |
| `PRODUCT.md`, `DESIGN.md` | Impeccable: người dùng/ràng buộc; token/luật thiết kế (chỉ khi có) |
| `docs/superpowers/` | `specs/` và `plans/` của từng feature (chỉ khi dùng Superpowers) |
| `.claude/rules/` | Luật nạp theo `paths:` (testing, ...) (chỉ khi có) |
| `.github/workflows/` | CI; chạy đúng lệnh của mục Commands |

## Commands
- **Verify trước khi báo xong:** `<lệnh gộp, vd make verify>` (khớp CI). Từng app (chạy từ root): `<lệnh>`; lệnh theo cwd của app ở file lồng.
- Chạy dev: `<lệnh>` (cổng, env cần có).
- Chạy một test: `<lệnh API>`; `<lệnh web>`.
- Lệnh trong config chỉ là placeholder (`echo ok`, `exit 0`) thì không ghi là verify; ghi vào Gotchas rằng chưa có cổng verify thật.
- Báo xong chỉ khi lệnh verify xanh và đã đọc output; dẫn lệnh và kết quả làm bằng chứng.

## Workflow
<Khi team dùng Superpowers: chuỗi giai đoạn + nơi lưu spec/plan. Bỏ cả mục nếu không dùng.>
- Việc nhiều bước: vào plan mode trước khi code.
- Review bằng agent không thấy cuộc trò chuyện; không tự duyệt diff của chính mình.

## Design (chỉ FE có Impeccable)
- Trước mọi thay đổi UI, đọc `PRODUCT.md` và `DESIGN.md`; trước khi sửa một trang, đọc brief của nó trong `.impeccable/surfaces/`.
- Trang chưa có brief → `/impeccable shape` trước khi code. Đổi token hoặc thị giác đã duyệt → `/impeccable document`.

## Boundaries
- Luôn làm: <việc>
- Hỏi trước: <việc>
- Không làm: <ràng buộc đắt giá> — làm thay thế: <cách đúng>

## Contract giữa các app
- <Hợp đồng API↔web: schema ở đâu, kiểu phía kia ở đâu, test nào bảo vệ. Đổi một phía phải đổi cả hai.>

## Conventions
- <Quyết định không thấy trong code; nơi chứa nguồn sự thật.>

## Gotchas
- <Bằng chứng từ repo: script trỏ file thiếu, config rỗng, spec còn mở, tài liệu mô tả stack cũ, comment `NEVER/DO NOT/DEPRECATED` trong source (kèm file:dòng).>
```

Root không chứa: lệnh/quy ước riêng của một app (đẩy xuống file lồng), luật testing chi tiết (vào `.claude/rules/` hoặc file lồng), nội dung `DESIGN.md`.
