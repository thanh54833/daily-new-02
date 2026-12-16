# Cloudflare smoke (Task 1) — 2026-12-16

Deploy thử bỏ đi `daily-new-smoke` (Python Worker, `apps/api/entry.py`) bằng workflow `deploy-smoke.yml`, token ở GitHub Secrets. Kết quả đo từ IP Cloudflare.

## Giới hạn từ docs chính thức (developers.cloudflare.com, đọc 2026-12-16)
- Workers limits: CPU mỗi request Free 10 ms, Paid 5 phút (mặc định 30 giây); Cron Trigger: Paid 5 phút (mặc định 30 giây) nếu chu kỳ < 1 giờ, **15 phút nếu chu kỳ ≥ 1 giờ**; subrequest Free 50, Paid 10.000; bộ nhớ 128 MB; startup 1 giây; 6 kết nối đồng thời. (/workers/platform/limits/)
- D1: tối đa **100 tham số bind mỗi truy vấn**; 1000 truy vấn mỗi lần gọi Worker (Paid) / 50 (Free); `db.batch()` tính là một truy vấn; câu SQL tối đa 100 KB; không nêu số câu tối đa trong một batch. (/d1/platform/limits/)
- Cron: cú pháp 5 trường, giờ UTC, thay đổi có thể mất tới 15 phút để có hiệu lực. (/workers/configuration/cron-triggers/)
- Assets: `assets.directory`, `not_found_handling: "single-page-application"`, `run_worker_first: ["/api/*"]`. (/workers/static-assets/)
- Pricing Paid: tối thiểu $5/tháng, 30 triệu ms CPU gồm sẵn, thêm $0,02 mỗi triệu ms. (/workers/platform/pricing/)
- Docs Python không nêu: phiên bản Node, cầu ASGI, D1 từ Python, httpx/bs4. Các điểm này đã kiểm bằng thực nghiệm dưới đây.

## Kết quả thực nghiệm
- **Công cụ:** `pywrangler` cần Node ≥ 22.19 (máy dev có 22.22.2 qua nvm; CI dùng `node-version: 22`). Runtime thực tế là Python 3.14 trên Pyodide. `uvicorn[standard]` (httptools) làm vendor thất bại → chuyển `uvicorn` sang dev group.
- **Bundle:** `app/` phải nằm cùng thư mục với `main` (symlink từ `src/` không được theo). Hiện đặt `entry.py` ở gốc `apps/api`; wrangler đang kéo cả `.venv/**/*.py` vào bundle (cần loại trừ ở Task 5).
- **httpx không chạy trên Pyodide:** `NotImplementedError: SSL is not supported in Pyodide` ngay khi tạo `AsyncClient`. Cần adapter bọc `fetch` của Workers (đã chạy thử trong `entry.py`, nguồn chỉ dùng `get`, `status_code`, `text`, `is_success`, `raise_for_status`) → làm ở Task 2 bước 6.
- **beautifulsoup4 + `html.parser`, fastapi, pydantic chạy được** trên Pyodide Worker; ASGI bridge `asgi.fetch(app, request.js_object, self.env)` chạy được.
- **Nguồn từ IP Worker:** opencode, openrouter, openrouterapps, skillssh, arena đều lấy và parse được. Arena (dataset Hugging Face) hai lần bị timeout 30 giây rồi lần khác chỉ mất 0,8–3 giây → cần giữ timeout và retry hiện có. **github: không token thì báo hết quota 60 req/giờ** (cả cục bộ lẫn từ Worker) → cần secret `LEADERBOARD_GITHUB_TOKEN`.
- **CPU (cpuTime từ `wrangler tail`, request đã nạp sẵn module ở cấp module):** khởi động nguội 0,9–1,5 giây CPU cho một nguồn; request nóng 4–16 ms CPU. Một lần có CPU P99 2,02 giây trong analytics. Đây không thể là gói Free (10 ms), nên tài khoản đang ở gói Paid hoặc tương đương; giới hạn mặc định 30 giây/5 phút rộng hơn nhiều so với số đo.
- **Import ở cấp module quan trọng:** khi `import` nằm trong hàm request thì khoảng 40% request lạnh bị Cloudflare cắt (mã 1101/1102, ~3 giây). Đưa import lên cấp module (để snapshot lúc deploy) giảm mạnh nhưng chưa dứt hẳn: khi bắn nhiều request liên tiếp vào isolate mới vẫn còn vài lỗi 1101/1102 cách nhau ~3 giây; khi cách nhau 45 giây thì 10/10 thành công.
- `limits.cpu_ms` trong wrangler không được áp (settings báo `limits: None`) và không cần; đã bỏ.

## Quyết định
(a) Mọi nguồn lấy được từ IP Worker; github cần token. (b) CPU nằm trong giới hạn Paid với biên rất rộng (≈1,5 giây so với 30 giây) → **tiếp tục với Python**, không lùi sang B. Rủi ro còn lại: lỗi 1101/1102 ở lần khởi động nguội khi có nhiều request dồn; kiểm lại bằng tick cron thật ở Task 7 và thêm retry nếu cần. (c) Cần adapter HTTP (Task 2 bước 6).
