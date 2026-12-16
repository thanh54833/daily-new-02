# Chuyển API leaderboard sang FastAPI trên Cloudflare — thiết kế

Ngày: 2026-12-16 · Trạng thái: chờ duyệt

## Ý định và lý do
Chạy **toàn bộ app (web + API + lịch lấy dữ liệu) trên Cloudflare**, rẻ và ít vận hành, thay vì giữ API .NET cần một máy chủ chạy liên tục và một đĩa bền cho SQLite. Người dùng muốn FastAPI (Python) cho API. Đây là thay đổi kiến trúc hosting; **sản phẩm giữ nguyên**: cùng trang leaderboard, cùng nguồn, cùng hành vi.
Người dùng: chủ repo (spec gốc: chạy local, một người dùng). Việc deploy lên Cloudflare đổi giả định "chỉ chạy local" của spec `2026-12-16-leaderboard-hub-design.md`; mục "Tác động lên spec cũ" ở dưới ghi rõ.

## Mục tiêu
- API FastAPI trên Cloudflare Python Workers, **giữ nguyên hợp đồng HTTP** để `apps/web` không phải sửa logic (chỉ đổi cấu hình dev/deploy):
  - `GET /api/leaderboards` — danh sách thẻ (mỗi board tối đa 10 entry).
  - `GET /api/leaderboards/{sourceId}/{boardId}` — một board, đủ entry; 404 dạng ProblemDetails nếu không có.
  - `POST /api/leaderboards/{sourceId}/refresh` — lấy ngay một nguồn; 404/403/429 (kèm `Retry-After`).
  - Hình dạng JSON của thẻ/entry y hệt bản .NET (`BoardCard`, `EntryDto`, `RefreshResponse` ở `LeaderboardDtos.cs`; kiểu TS ở `useLeaderboards.ts`). Builder phải đọc hai file này và giữ **tên trường và kiểu chính xác**.
- Chuyển cả 5 nguồn: OpenRouter, OpenCode, Artificial Analysis, Arena, GitHub Stars (chu kỳ hiện có: 3h OpenCode, 6h các nguồn còn lại).
- Lưu snapshot ở D1, giữ ngữ nghĩa hiện tại: snapshot không ghi đè; snapshot lỗi vẫn ghi nhưng thẻ hiển thị snapshot thành công gần nhất; trạng thái ok/stale/error/empty tính như `BoardStatus.Compute`; giữ 30 ngày, luôn giữ snapshot ok mới nhất của mỗi board.
- Lịch lấy dữ liệu bằng Cron Trigger; web tĩnh phục vụ từ cùng Worker/domain (không CORS, không proxy).
- CI và deploy bằng GitHub Actions.
- Cuối cùng **xóa `apps/api` (.NET)**, cập nhật `AGENTS.md`.

## Non-goals
- Tính năng mới (tin tức, đổi hạng/lịch sử trên UI, nguồn mới).
- Di chuyển dữ liệu từ `leaderboard.db` cũ (là dữ liệu thử, nguồn sẽ lấy lại).
- Đăng nhập cho người đọc, nhiều người dùng, custom domain/DNS.
- Tối ưu hiệu năng ngoài mức cần để nằm trong giới hạn CPU.

## Anti-goals
- Thay đổi hợp đồng JSON làm vỡ web mà không báo.
- Bịa hoặc đoán số khi parse hỏng (giữ nguyên nguyên tắc: thà báo lỗi).
- Một nguồn hỏng hoặc vượt CPU làm các nguồn khác ngừng chạy; lỗi phải thành snapshot lỗi, không im lặng.
- Chi phí bất ngờ: không có vòng lặp cron/refresh mất kiểm soát.
- Endpoint refresh mở cho cả thế giới không bảo vệ.

## Ràng buộc và bằng chứng từ spike (2026-12-16, chạy cục bộ, bỏ đi)
- Python Workers GA, hỗ trợ FastAPI chính thức; D1 và Cron Triggers dùng được từ Python (đã chạy thử cả ba: route FastAPI, ghi/đọc D1, handler `scheduled`).
- Parse fixture OpenRouter (10 dòng, 21 KB) bằng BeautifulSoup `html.parser`: **11–18 ms khi nóng, 40 ms lần đầu**, thời gian tường trên máy dev, chưa phải CPU time của Cloudflare. Nếu giới hạn CPU gói free là khoảng 10 ms mỗi lần gọi (hiểu biết của tác giả, **chưa kiểm trên trang pricing**) thì gói free không đủ.
- **Quyết định đã chốt với người dùng: chấp nhận gói Workers Paid** (khoảng $5/tháng, giá chưa kiểm) nếu cần. Spec không thiết kế để nằm trong gói free.
- `NULL` từ D1 ra `None` đúng kiểu với `workers-py` 1.17 / `workers-runtime-sdk` 1.9 (blog cũ nói là dict rỗng; vẫn nên có test cho cột NULL).
- `res.results` đã là list Python (không cần `.to_py()`) ở bản SDK trên.
- `pywrangler dev` cần **Node ≥ 22.19** (máy dev mặc định Node 20); CI và docs repo phải ghi rõ. Python ≥ 3.12; công cụ `uv`.
- Cloudflare chỉ cho cài gói Python thuần hoặc có wheel Pyodide; thư viện parse HTML và client HTTP phải kiểm trước khi chốt.
- Arena từng bị Cloudflare chặn 403 với client thường (spec cũ); nay có fixture JSON nên nguồn đã có đường lấy khác. Khi gọi **từ Worker** (IP của Cloudflare) hành vi các nguồn đứng sau Cloudflare có thể khác bản chạy local; phải thử từng nguồn khi deploy.
- Quy ước repo giữ nguyên: spec ở `docs/superpowers/specs/`, plan ở `docs/superpowers/plans/`; test viết trước; không commit secret; web theo `PRODUCT.md`/`DESIGN.md` (không đụng UI trong dự án này).
- Khi deploy thật cần tài khoản và API token Cloudflare của chủ repo: **không đưa vào repo**, đặt ở GitHub Secrets; agent không tự deploy khi chưa được cho phép.

## Các cách đã cân nhắc
- **A (đã chọn): FastAPI trên Python Workers + D1 + Cron Triggers.** Theo ý người dùng (Python/FastAPI) và mục tiêu "chạy trên Cloudflare". Đánh đổi: Pyodide chậm hơn, gói Paid gần như chắc chắn, gói/thư viện bị giới hạn.
- B: Hono/TypeScript trên Workers + D1. Nhanh hơn, nhiều khả năng nằm trong gói free, dùng chung type với web. Người dùng không chọn.
- C: giữ .NET qua Cloudflare Containers. Ít sửa code nhưng đĩa tạm thời, scheduler nền không ổn định, giá/trạng thái chưa kiểm chứng.
- Ngoài Cloudflare: web ở Cloudflare + .NET ở Railway/Fly.io. Gần như không phải sửa code nhưng tốn tiền hằng tháng và không "toàn bộ trên Cloudflare".

## Thiết kế (phần đã quyết)
- **Một Worker** phục vụ cả API (`/api/*`, FastAPI) và web tĩnh (assets từ `apps/web/dist`, fallback SPA về `index.html`). Binding D1 tên `DB`. Một Cron Trigger gọi handler `scheduled`.
- **Lớp lưu trữ** là một interface nhỏ (ví dụ `SnapshotStore` dạng Protocol) với hai cài đặt: D1 (chạy thật) và SQLite in-memory (test chạy bằng CPython thường, không cần runtime Workers). Chỉ cần: save ok, save error, latest theo (board, status), last fetch theo nguồn, prune, cooldown/lease.
- **Nguồn dữ liệu** là một Protocol tương đương `ILeaderboardSource`: `id`, `display_name`, `interval`, `boards`, `fetch()` trả danh sách board đã chuẩn hóa. Parser là hàm thuần (HTML/JSON vào, entry ra) để test bằng fixture hiện có (giữ nguyên các file trong `apps/api/tests/Api.Tests/Fixtures`).
- **Lõi ingest** port `IngestionRunner` và `BoardStatus`: lỗi từng nguồn thành snapshot lỗi; bảng thiếu/rỗng thành snapshot lỗi; có khóa chống chạy trùng một nguồn.
- **Lỗi API:** ProblemDetails (`application/problem+json`, RFC 9457) cho 404/403/429 và lỗi validation, tương đương `GlobalExceptionHandler`.
- **CI:** mỗi PR chạy test+lint API (pytest, ruff) và web (`npm run lint`, `npm test`, `npm run build`). Deploy lên Cloudflare khi push `main` bằng `cloudflare/wrangler-action` (Node 22+).
- **Thứ tự chuyển (song song rồi cắt):** xây `apps/api-py` bên cạnh `apps/api`; chuyển nguồn từng cái, mỗi cái có test fixture; kiểm tương đương với .NET trên cùng fixture; trỏ web dev sang Worker; deploy; rồi xóa `apps/api`, đổi tên thư mục (hoặc giữ tên) và cập nhật `AGENTS.md`. Cắt .NET chỉ sau khi cả 5 nguồn đạt tương đương.

## Chi tiết tự quyết (người dùng chưa xác nhận, cần xem khi đọc)
- Thư mục tạm `apps/api-py`; sau khi cắt có thể đổi thành `apps/api`.
- **Refresh tay:** vì không còn "localhost", endpoint yêu cầu header bearer với secret `REFRESH_TOKEN` (Worker secret). Giữ cooldown 1 phút mỗi nguồn nhưng lưu ở D1 (Worker không giữ trạng thái trong bộ nhớ). Không có secret thì refresh trả 403.
- **Chống chạy trùng:** thay semaphore trong bộ nhớ bằng một "lease" ngắn hạn (dòng có `locked_until`) trong D1.
- **Lịch:** một Cron Trigger mỗi 15 phút (thay vòng tick 1 phút của .NET); mỗi lần chỉ chạy nguồn đã đến hạn theo `interval`, rồi prune. Lần đầu (chưa có snapshot) nguồn chạy ngay ở tick kế tiếp; thêm `POST refresh` để kích tay.
- **Thời gian:** lưu `fetched_at` dạng epoch mili giây UTC (số nguyên) để sắp xếp được trong SQLite/D1.
- **Giao dịch ghi:** dùng `batch` của D1 khi ghi nhiều dòng entry để giảm số truy vấn (giới hạn truy vấn mỗi lần gọi cần kiểm).
- **Parse HTML:** bắt đầu bằng BeautifulSoup + `html.parser`; nếu CPU quá cao thì thử `lxml` (nếu có wheel Pyodide) hoặc cách trích tối giản (regex/chuỗi) cho từng nguồn, miễn vẫn kiểm tiêu đề cột/số dòng như hiện tại.
- **HTTP client:** `httpx`/`fetch` async của Workers; đặt timeout cho mọi request (thay cho `CancellationToken`).
- **Cấu hình:** chu kỳ từng nguồn là hằng trong code (hoặc biến trong wrangler config); token GitHub là Worker secret.
- **Web dev:** `API_URL` trỏ tới `pywrangler dev` (cổng do builder chọn); production không cần proxy.

## Tiêu chí hoàn thành
- Với cùng fixture, từng parser Python ra cùng entry (rank, name, value, unit, extra) như parser .NET; test pytest chạy xanh.
- Test endpoint (ASGI client) cho cả 3 route, gồm 404/403/429 và các trạng thái ok/stale/error/empty.
- `apps/web`: `npm run lint`, `npm test`, `npm run build` vẫn xanh không đổi logic.
- Deploy thật lên Cloudflare (khi được phép) và đọc **CPU time thực** của một lần cron đầy đủ cả 5 nguồn từ dashboard; ghi số đó vào report. Nếu vượt giới hạn gói Paid thì dừng và quay lại thiết kế.
- Sau cắt: không còn `apps/api` .NET; `AGENTS.md` đúng với kiến trúc mới.

## Tác động lên spec cũ
`2026-12-16-leaderboard-hub-design.md` ghi "chạy local, không deploy production, SQLite, `BackgroundService`, endpoint chỉ localhost". Spec này thay các điểm đó: deploy Cloudflare, D1, Cron, refresh có secret. Cần đánh dấu spec cũ là bị thay thế một phần khi duyệt xong.

## Việc để builder quyết
Cấu trúc thư mục Python chi tiết, tên bảng/cột D1 và migration (D1 migration của wrangler), thư viện HTTP/parse cụ thể (sau khi kiểm Pyodide), cách truyền binding `env` vào FastAPI dependency, cổng dev, định dạng log, tên secret/biến phụ, cấu hình CI chi tiết (cache `uv`/npm), cách chạy một smoke test với `pywrangler dev`.
