# Interop: AGENTS.md và CLAUDE.md

Nguồn: tài liệu Claude Code "How Claude remembers your project" (code.claude.com/docs/en/memory), đọc 2026-12-16. Kiểm lại nếu phiên bản Claude Code đổi; xác nhận thực tế bằng `/memory`.

## Claude Code nạp file thế nào

- Mặc định chỉ đọc `AGENTS.md` khi **không** có `CLAUDE.md`, `.claude/CLAUDE.md` hay `CLAUDE.local.md` ở thư mục làm việc hoặc thư mục cha. `~/.claude/CLAUDE.md` toàn cục và `.claude/rules/` không tính.
- Đầu phiên: mọi `AGENTS.md` từ thư mục làm việc đi lên. Trong phiên: `AGENTS.md` của thư mục con nạp khi Claude mở file ở đó bằng công cụ Read và thư mục con không có `CLAUDE.md` riêng.
- `@path` trong file được mở rộng và nạp cùng file; import không giảm chi phí context.
- File nạp theo yêu cầu bị giới hạn kích thước (200K context: 40.000 ký tự; vượt thì chỉ nhận phần đầu). Đo bằng `wc -m`.
- `.claude/rules/*.md` có `paths:` nạp khi Read/Write/Edit file khớp. Dùng cho luật phải đúng khi tạo file mới.
- Cài đặt `/config` → Project instructions: `claude-md-and-agents-md` nạp cả hai.

## Chính sách chọn

| Tình huống | Làm |
|---|---|
| Không có `CLAUDE.md` nào trong repo | Chỉ `AGENTS.md`. Xác nhận bằng `/memory`. |
| Root có `CLAUDE.md` | Thêm dòng `@AGENTS.md` vào đầu (diff cho user duyệt). |
| Root có `CLAUDE.md` và có `AGENTS.md` lồng | Mỗi thư mục có AGENTS.md lồng thêm `CLAUDE.md` chứa `@AGENTS.md`, nếu không file lồng không được nạp. |
| `CLAUDE.md` có nội dung riêng của Claude | Giữ nguyên; chỉ thêm import. Không chép nội dung sang `AGENTS.md`. |
| Có file instruction của công cụ khác (`.cursor/rules`, v.v.) | Liệt kê trong report, không sửa; nêu file nào chưa import `AGENTS.md`. |

Ưu tiên import hơn symlink: symlink có thể xóa nội dung riêng của từng công cụ.

## Công cụ khác (nguồn thứ ba, chưa kiểm chứng)

Theo các skill bên thứ ba đã đọc: Codex nối file từ root xuống thư mục hiện tại với trần khoảng 32 KiB, nên giữ cả chuỗi dưới 16 KiB; một luật chỉ nằm ở file lồng sẽ không thấy khi phiên bắt đầu ở root. Vì vậy luật phải đúng ở mọi nơi nằm ở root.
