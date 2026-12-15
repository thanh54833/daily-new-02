# Bộ nhớ lâu dài của agent (.cursor/memory)

Đây là cơ chế memory dạng file, thay cho "memories" tự động của các trợ lý cloud. Agent trong Cursor local đọc các file này ở **đầu mỗi task** và ghi bổ sung ở **cuối mỗi task** (xem rule `.cursor/rules/memory.mdc`). Vì file nằm trong repo và được commit vào git, bộ nhớ đi theo dự án, xem được lịch sử thay đổi, và chia sẻ được giữa các máy/agent.

## Các file

| File | Nội dung | Khi nào cập nhật |
|------|----------|------------------|
| `user-profile.md` | Thông tin ổn định về người dùng (tên, vai trò, công cụ, tài khoản) | Khi có thông tin mới hoặc thay đổi về người dùng |
| `behavior.md` | Sở thích làm việc lâu dài (ngôn ngữ, chuẩn chất lượng, cách báo cáo) | Khi người dùng nêu một sở thích/yêu cầu mang tính thường trực |
| `project.md` | Nhật ký quyết định của dự án daily-new (mục tiêu, stack, kiến trúc, quy ước) | Khi có quyết định hoặc thay đổi quan trọng của dự án |
| `journal.md` | Ghi chú ngắn theo phiên làm việc (đã làm gì, còn gì dở) | Cuối mỗi phiên có việc đáng ghi lại |

## Định dạng

- Mỗi dòng là một mục có ngày: `- [YYYY-MM-DD] <một câu tự đủ nghĩa>`.
- Chỉ ghi sự thật bền vững, không ghi chi tiết tạm thời của một lần chạy.
- Không trùng lặp: nếu đã có mục tương đương thì không thêm lại.
- Khi một sự thật không còn đúng: **không xoá lịch sử**; thêm mục mới ghi rõ điều gì thay đổi và từ khi nào, ví dụ `- [2026-12-20] Stack đổi từ X sang Y (thay cho quyết định ngày 2026-12-15).`, và có thể đánh dấu mục cũ bằng `(đã thay thế YYYY-MM-DD)`.
- **Không bao giờ** lưu mật khẩu, token, API key, cookie, private key hay dữ liệu nhạy cảm. Chỉ ghi *tên* biến môi trường nếu cần.

## Bảo trì

- Người dùng có thể tự sửa/xoá mục trong các file này bất cứ lúc nào; agent coi nội dung hiện tại là nguồn sự thật.
- Khi file quá dài, agent có thể gom các mục trùng/cũ thành mục tóm tắt, nhưng giữ lại lịch sử thay đổi quan trọng.
