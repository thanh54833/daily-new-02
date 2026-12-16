# Leaderboard Hub — thiết kế

Ngày: 2026-12-16 · Trạng thái: chờ duyệt. **Bị thay thế một phần** bởi `2026-12-16-fastapi-cloudflare-migration-design.md`: hosting (Cloudflare Worker + D1 + Cron thay cho local/SQLite/`BackgroundService`) và endpoint refresh (bearer token thay cho chỉ localhost).

## Ý định và lý do
Một nơi duy nhất để **xem nhanh** các bảng xếp hạng/leaderboard AI và dev (model, mức dùng, repo star). Sau này sẽ gom thêm **tin tức** và nhiều loại nguồn khác. Người dùng: chỉ chủ repo, chạy local, không đăng nhập. Vì nguồn sẽ tăng dần, tiêu chí thiết kế số một là **thêm một nguồn mới phải rẻ**.

## Mục tiêu
- Trang tổng quan hiển thị top N của mỗi nguồn dưới dạng "thẻ", kèm thời điểm cập nhật.
- Mỗi lần lấy dữ liệu lưu thành **snapshot** (không ghi đè), để sau này có xu hướng/lịch sử mà không phải làm lại. Bản đầu chỉ hiển thị snapshot mới nhất.
- Một nguồn hỏng chỉ làm thẻ của nó báo lỗi (kèm snapshot cũ nếu có); các thẻ khác vẫn chạy.
- Thêm nguồn = thêm một thư mục feature + đăng ký, không sửa lõi.

## Non-goals (bản đầu)
- Tin tức, so sánh chéo giữa nguồn, biểu đồ lịch sử (chỉ lưu dữ liệu để dành).
- Đăng nhập, nhiều người dùng, deploy production, thông báo/alert.
- Nguồn arena.ai (xem Ràng buộc).

## Anti-goals
- Dữ liệu bịa hoặc "đoán" khi scrape hỏng: thà báo lỗi còn hơn hiện số sai.
- Một nguồn làm sập cả trang hoặc làm job lấy dữ liệu dừng.
- Scrape dồn dập: tần suất lấy thấp, tôn trọng robots.txt.

## Ràng buộc (đã kiểm tra 2026-12-16)
| Nguồn | Hiện trạng | Cách lấy dự kiến |
|---|---|---|
| OpenRouter | `api/v1/models` là JSON công khai; trang Rankings là Next.js (có dữ liệu RSC nhúng + 6 bảng HTML) | JSON nếu có endpoint cho rankings, nếu không phân tích HTML/RSC |
| OpenCode Data | Có JSON công khai `https://opencode.ai/data/index.json` (mục `leaderboard.pastWeek`/`pastDay`: rank, name, lab, tokens, changePercent); robots.txt mời agent | Đọc JSON, không cần parse HTML (cập nhật 2026-12-16 sau khi kiểm tra) |
| Star History | Là công cụ vẽ, không phải bảng xếp hạng; dữ liệu gốc là số sao GitHub | Dùng GitHub API cho danh sách repo theo dõi (cần token để khỏi bị rate-limit) |
| Artificial Analysis | Next.js, 1 bảng HTML + RSC nhúng (~1.3MB) | Phân tích RSC/HTML; robots cho phép |
| arena.ai (LMArena) | **403, Cloudflare challenge** với client thường | Cần trình duyệt headless hoặc nguồn thay thế; hoãn |

- Theo AGENTS.md: slice `Features/<Feature>` với `Map<Feature>Endpoints()` trong `Program.cs` dưới group `api`; test endpoint bằng `WebApplicationFactory` trước; version package chỉ ở `Directory.Packages.props`; warning là lỗi; truyền `CancellationToken`; lỗi trả ProblemDetails.
- Web: feature trong `src/features/<feature>`, hook `use<Name>` bằng TanStack Query, dùng token/class của `DESIGN.md` (`.panel`, `.btn-pad`, `.tb-cell`…), không thêm màu/font mới. Cần brief `/impeccable shape` cho trang mới và cập nhật `PRODUCT.md` (hiện ghi "mục đích chưa quyết định").
- Trạng thái UI phải nêu rõ: loading / empty / error / stale (dữ liệu cũ).

## Các cách đã cân nhắc
- **A (đã chọn): API .NET scrape theo lịch, lưu SQLite, web đọc qua API.** Khớp vertical slice, có lịch sử, nguồn là module cắm vào. Đánh đổi: arena.ai cần headless browser trong API (hoãn).
- B: script Node+Playwright chạy cron ghi JSON. Dễ với site nặng JS, nhưng thêm runtime thứ ba và lệch quy ước repo.
- C: lấy trực tiếp khi mở trang, chỉ cache. Đơn giản nhưng không lịch sử, chậm lần đầu, nguồn chặn là mất dữ liệu.

## Thiết kế (phần đã quyết)
- **Lưu trữ:** SQLite (một file local). Bảng: `Source` (id, tên, loại), `Snapshot` (id, sourceId, board, fetchedAt, status, lỗi), `Entry` (snapshotId, rank, tên, giá trị chính, giá trị phụ dạng JSON). Snapshot lỗi vẫn ghi lại (status + thông báo) nhưng thẻ luôn hiển thị snapshot thành công gần nhất.
- **Lõi nguồn:** một interface (ví dụ `ILeaderboardSource`) mỗi nguồn cài đặt, trả về danh sách board, mỗi board là danh sách entry đã chuẩn hoá. Lõi lo lịch chạy, lưu snapshot, cô lập lỗi theo nguồn, timeout.
- **Lịch:** `BackgroundService` lấy mỗi nguồn theo chu kỳ riêng (mặc định vài giờ), thêm endpoint kích hoạt tay một nguồn để thử.
- **API:** đọc snapshot mới nhất, ví dụ liệt kê nguồn + board và lấy entry của một board; dạng chính xác để builder quyết.
- **Web:** trang tổng quan dạng lưới thẻ, mỗi thẻ là một board (top 5–10) với nhãn nguồn, thời điểm cập nhật, trạng thái lỗi/stale; bấm vào xem đủ danh sách. Phong cách PCB: cam "net" chỉ dành cho thứ đang được theo dõi (thay đổi hạng, lỗi).
- **Bản đầu gồm:** lõi + lưu trữ + OpenCode Data (dễ nhất, chứng minh khuôn) + OpenRouter + trang tổng quan. Artificial Analysis, Star History (GitHub), arena.ai là các bước tiếp theo, mỗi cái một vòng nhỏ.

## Chi tiết bổ sung sau builder check (đều là lựa chọn của mình)
- **OpenRouter:** lấy từ trang Rankings (HTML render sẵn có 6 bảng, 10 dòng mỗi bảng): Top models today/month, trending, theo task, v.v. `api/v1/models` chỉ là danh mục, không có hạng nên không dùng làm bảng xếp hạng. Bản đầu lấy bảng "Top Models" (cột Rank, Model, Author, Tokens, Change). Parser **kiểm tra tiêu đề cột và số dòng**; lệch thì snapshot ghi trạng thái lỗi, không hiện số đoán.
- **Entry chuẩn hoá:** `rank` (int), `name` (string), `value` (số, nullable) + `unit` (ví dụ `tokens`, `stars`, `score`) để định dạng ở web; dữ liệu phụ (author, change…) ở JSON. Board có khoá ổn định (`openrouter/top-models`), không dùng tiêu đề hiển thị.
- **Đổi hạng:** bản đầu **không** tính; màu cam "net" chỉ dùng cho trạng thái lỗi/stale. Dữ liệu snapshot đã đủ để thêm sau.
- **Stale:** snapshot thành công cuối cũ hơn 2× chu kỳ của nguồn. Chưa có snapshot nào = trạng thái empty; scheduler lấy ngay khi API khởi động nếu nguồn chưa có snapshot.
- **Lưu trữ:** file SQLite ở `apps/api/data/` (gitignore), tạo tự động lúc chạy (EnsureCreated, chưa cần migration). Giữ 30 ngày snapshot, dọn khi mỗi lần lấy.
- **Cấu hình:** chu kỳ từng nguồn ở `appsettings.json`; token GitHub (sau này) ở user-secrets/biến môi trường.
- **Test:** parser test bằng HTML fixture lưu trong repo, không gọi mạng; endpoint test bằng `WebApplicationFactory`.
- **Endpoint kích hoạt tay:** chỉ localhost, trả trạng thái snapshot mới, mỗi nguồn cooldown tối thiểu 1 phút.
- **Thứ tự việc web:** viết brief `/impeccable shape` và cập nhật `PRODUCT.md` trước, rồi mới code trang.

## Việc để builder quyết
Tên bảng/cột và đường dẫn endpoint cụ thể, thư viện parse HTML (ví dụ AngleSharp) và EF Core vs Dapper cho SQLite, chu kỳ lấy chính xác, cách chuẩn hoá giá trị giữa các board (token, điểm, sao), bố cục lưới và responsive, danh sách board nào của mỗi nguồn được hiển thị đầu tiên.

## Các lựa chọn mình tự quyết (người dùng chưa xác nhận)
- SQLite, chạy local, một người dùng, không auth.
- Bản đầu chỉ 2 nguồn (OpenCode, OpenRouter); arena.ai hoãn vì Cloudflare.
- Star History được hiểu là "repo star ranking qua GitHub API" chứ không scrape site.
