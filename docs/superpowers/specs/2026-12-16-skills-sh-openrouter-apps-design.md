# Thêm nguồn skills.sh và OpenRouter Apps — thiết kế (bản ngắn)

Ngày: 2026-12-16 · Trạng thái: chờ duyệt · Cỡ việc: nhỏ (hai nguồn theo khuôn `LeaderboardSource` có sẵn)

## Ý định và lý do
Chủ repo muốn **xem nhanh app nào đang dùng nhiều token** (OpenRouter Apps) và **skill nào được cài nhiều** (skills.sh) ngay trên hub leaderboard, cùng chỗ với các thẻ hiện có.

## Mục tiêu
- Hai nguồn mới hiện thành thẻ trên trang leaderboard, có ghi nguồn, thời điểm cập nhật và trạng thái lỗi/stale như các thẻ khác.
- Mỗi lần lấy lưu snapshot như các nguồn còn lại.

## Non-goals
- Dùng API JSON của skills.sh (cần token Vercel OIDC, chưa có), tìm kiếm/chi tiết/audit skill, hơn ~200 dòng.
- Các bảng OpenRouter Apps theo danh mục khác (Productivity, Business…).
- Đổi hạng/xu hướng tự tính (chỉ hiện giá trị nguồn đã cho, ví dụ `change`).

## Anti-goals
- Hiện số đoán khi parse hỏng: lệch tiêu đề cột/cấu trúc thì snapshot ghi lỗi.
- Một nguồn hỏng làm hỏng nguồn khác.

## Ràng buộc (đã kiểm tra 2026-12-16)
- `skills.sh/api/v1/skills` trả **401** nếu không có Vercel OIDC token. Chỉ còn HTML của `/`, `/trending`, `/hot` (~200 dòng mỗi tab). Skill cùng repo bị gộp thành "+N more from owner/repo" nên hạng cách quãng; các dòng gộp bị bỏ. Tần suất lấy thấp.
- `openrouter.ai/apps` trả HTML dựng sẵn (HTTP 200). Mục "Global Ranking" (tab Today, 20 dòng: hạng, tên, mô tả, danh mục, tokens, **không có % đổi**) và 6 bảng danh mục (cột App, Tokens, 5 dòng, không có cột hạng, trong đó "Top Coding Agents"). % đổi chỉ có ở dải "Trending" (tuần) và không dùng.
- `skills.sh` chuyển hướng 308 sang `www.skills.sh` (client đã `follow_redirects`); `robots.txt` cho phép `/`, `/trending`, `/hot`. Giá trị cột của tab `hot` là lượt cài 1 giờ qua kèm `change`.
- Theo `apps/api/AGENTS.md`: parser test bằng fixture trong `tests/fixtures`, không gọi mạng; `filterwarnings = error`; đăng ký ở `build_sources`; thêm ghi nguồn ở `SourceCredits.tsx`. Hình JSON `/api/leaderboards` là hợp đồng với web, không đổi.

## Các cách đã cân nhắc (skills.sh)
- **A (đã chọn): đọc HTML ba tab.** Không cần khoá, khớp các nguồn hiện có. Đánh đổi: ~200 dòng, hạng cách quãng, dễ hỏng khi site đổi giao diện (báo lỗi ở thẻ).
- B: API JSON với token Vercel. Dữ liệu đầy đủ hơn nhưng cần token hết hạn được, không có thì tắt nguồn.
- C: cả hai (API nếu có token, không thì HTML). Nhiều code hơn mục đích "xem top" cần.

## Thiết kế (phần đã quyết)
- `app/sources/skills_sh.py`: ba board `skillssh/all-time`, `skillssh/trending`, `skillssh/hot`. Entry: `rank`, `name` (tên skill), `value` = số lượt cài, `unit` = `installs`, `extra`: `source` (`owner/repo` hoặc domain). Riêng `hot`, nếu HTML có thì đưa thêm `change`.
- `app/sources/openrouter_apps.py`: hai board `openrouterapps/top-today` (mục Global Ranking, `extra.category` nếu có) và `openrouterapps/top-coding-agents` (hạng = thứ tự dòng); `unit` = `tokens`, dùng `parse_token_count`.
- Cả hai: kiểm tra tiêu đề cột và số dòng tối thiểu, lệch thì `SourceParseError`. Chu kỳ mặc định 3 giờ, đổi được bằng `LEADERBOARD_INTERVAL_MINUTES_<NGUỒN>`.
- Web: thêm ghi nguồn vào `SourceCredits.tsx`; thẻ dùng lại component hiện có, không thêm token/màu mới. Nếu thẻ cần nhãn đơn vị `installs` thì chỉ thêm ở chỗ định dạng đơn vị.

## Để builder quyết
- Tên `extra` khác ngoài `source`/`change`/`category`.
- Số dòng tối thiểu hợp lý cho từng bảng; cách nhận diện tab trong HTML skills.sh.
- Cách ghi chú trên thẻ rằng dòng gộp đã bị bỏ (nếu cần).

## Cách kiểm tra
Test parser bằng fixture HTML chụp lại từ hai trang, test lệch tiêu đề → lỗi, test endpoint với nguồn giả; chạy `make verify-api` và `make verify-web`.
