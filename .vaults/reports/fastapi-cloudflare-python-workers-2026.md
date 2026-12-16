# FastAPI trên Cloudflare Python Workers thay API .NET: hosting và lộ trình

> Ngày tổng hợp: 2026-12-16
> Nguồn: docs và blog chính thức của Cloudflare, cộng bài so sánh/blog cá nhân (đọc qua WebSearch, chỉ đọc đoạn trích, chưa mở từng trang). Phần đánh giá và lộ trình là **tổng hợp của mình, chưa chạy thử** trên repo `daily-new`.
> **Cách hiểu yêu cầu:** "dùng FastAPI thay cho React JS" được hiểu là **FastAPI thay API .NET (`apps/api`)**. FastAPI là backend nên không thay được React; `apps/web` (React/Vite) giữ nguyên. Nếu ý bạn khác, báo lại để sửa report.

## 1. Kết luận ngắn

- Vercel không chạy .NET. Cloudflare Workers cũng không chạy .NET, trừ Cloudflare Containers (đĩa tạm, không hợp SQLite file và scheduler nền).
- **Python Workers đã GA, hỗ trợ chính thức FastAPI** (qua ASGI tích hợp), kèm D1 (binding) và Cron Triggers. Vì vậy "toàn bộ trên Cloudflare" khả thi nếu chấp nhận viết lại API sang Python.
- Rủi ro lớn nhất là **giới hạn CPU của gói free** khi parse HTML trên Pyodide (WASM). Chưa có số đo thực tế, phải làm spike trước khi cam kết (mục 6).
- Phương án đối chứng: giữ .NET, đặt API ở Railway/Fly.io, web ở Cloudflare. Gần như không phải sửa code nhưng tốn tiền hằng tháng.

## 2. Hiện trạng dự án (từ `AGENTS.md`)

- API .NET 10 Minimal API theo vertical slice, nguồn cắm qua `ILeaderboardSource` (OpenRouter, OpenCode).
- Lưu snapshot ở SQLite file `apps/api/src/Api/data/leaderboard.db`, scheduler nền, refresh tay chỉ từ localhost (cách nhau 1 phút).
- Test parser dùng fixture HTML trong `apps/api/tests/Api.Tests/Fixtures`.
- Web React 19/Vite, dev proxy `/api` sang cổng 5080.
- Chưa có CI (`.github` rỗng). Dự án còn ở trạng thái template nên chi phí viết lại thấp hơn so với khi đã có nhiều tính năng.

## 3. Vì sao không chọn Vercel / giữ .NET trên Cloudflare

| Phương án | Vấn đề |
|---|---|
| Vercel (web + API) | Không hỗ trợ .NET. Gói Hobby chỉ cho phi thương mại; free băng thông 100 GB/tháng |
| Cloudflare Workers chạy .NET | Không hỗ trợ |
| Cloudflare Containers chạy .NET | Đĩa container tạm thời nên mất `leaderboard.db`; container tự tắt khi rảnh nên scheduler nền không ổn định. Trạng thái GA, giá và yêu cầu gói chưa kiểm chứng. Không tìm thấy review cộng đồng cho .NET |
| Railway / Fly.io | Chạy được .NET và có volume, nhưng không có free lâu dài (xem mục 7) |

## 4. FastAPI trên Python Workers

**Đã xác nhận qua nguồn:**
- Python là ngôn ngữ first-class trên Workers, GA; FastAPI/Flask/Django chạy được.
- FastAPI chạy qua ASGI server tích hợp; D1, R2, KV, Durable Objects, Queues dùng qua binding.
- Cron Triggers chạy được Worker theo lịch.
- Package: hỗ trợ pure-Python và gói có trong Pyodide (wheel PyEmscripten). Gói native chưa có wheel thì không cài được.
- `threading`, `multiprocessing` import được nhưng không hoạt động (giới hạn WASM).

**Chỉ có từ một blog cá nhân, cần tự kiểm:**
- D1 trả `NULL` thành JsProxy rỗng; `.to_py()` biến thành dict rỗng. Phải xử lý `NULL` thủ công.

**Chưa kiểm chứng (suy luận của mình):**
- Parse HTML lớn bằng Python/Pyodide chậm hơn JS, dễ vượt giới hạn CPU gói free.
- Thư viện parse HTML dùng được (BeautifulSoup, selectolax...) cần tra danh sách package được hỗ trợ.
- Kích thước bundle và cold start với các dependency thực tế.

## 5. Ghép kiến trúc

| Hiện tại | Trên Cloudflare |
|---|---|
| React SPA (`apps/web`) | Workers static assets (hoặc Pages); fallback SPA `/* /index.html 200` |
| API .NET | FastAPI trên Python Workers |
| SQLite file | D1 |
| Scheduler nền | Cron Triggers |
| Refresh tay chỉ localhost | Endpoint được bảo vệ bằng secret (không còn khái niệm localhost) |
| User-secrets | Worker secrets |
| `ILeaderboardSource` | Giao diện/Protocol Python cho mỗi nguồn |
| Fixture + test parser | Giữ fixture HTML, viết lại test bằng pytest |

Web và API cùng domain nên không cần CORS hay proxy. Dev: `vite` proxy sang `wrangler dev` thay cho cổng 5080.

## 6. Spike bắt buộc trước khi viết spec

Mục tiêu: trả lời "gói free có đủ không" bằng số đo.

1. Tạo một Python Worker mẫu có FastAPI + D1.
2. Parse fixture `openrouter-rankings.html`, ghi vào D1.
3. Đo CPU time và kích thước bundle; thử chạy qua Cron Trigger.
4. Kiểm tra xử lý `NULL` từ D1.

Quyết định sau spike:
- CPU trong giới hạn free: chọn FastAPI toàn Cloudflare.
- Vượt: nâng Workers Paid (khoảng $5/tháng, cần xác nhận giá hiện tại), hoặc chuyển Hono/TypeScript, hoặc quay lại phương án .NET + Railway.

## 7. So sánh các hướng

| Hướng | Chi phí dự kiến | Công sửa code | Ghi chú |
|---|---|---|---|
| Web Cloudflare + FastAPI Python Workers + D1 | Free hoặc khoảng $5/tháng (chưa kiểm chứng) | Viết lại API | Một chỗ, không CORS. Rủi ro CPU/Pyodide |
| Web Cloudflare + Hono/TypeScript Workers + D1 | Tương tự | Viết lại API | Native trên Workers, ít vướng package, chia sẻ type với web. Mình nghiêng về hướng này nếu không cần Python |
| Web Cloudflare + .NET trên Railway | Vài đô/tháng | Gần như không | Railway: trial 30 ngày + $5 một lần, sau đó gói Free (docs ghi $1 hoặc $5 usage/tháng, hai trang không khớp). Không đủ chạy 24/7 |
| Web Cloudflare + .NET trên Fly.io | Trả theo mức dùng | Gần như không | Gói free chỉ còn cho tài khoản cũ (trước 10/2024). Một nguồn ghi nhận nhiều sự cố giữa 2026 |

Cộng đồng (blog, không có thread Reddit): web SPA nghiêng về Cloudflare; API .NET nghiêng về Railway (bắt đầu) rồi Fly.io. Không có review cho .NET trên Cloudflare Containers.

## 8. CI/CD với GitHub Actions

- CI mỗi PR: API (pytest hoặc `dotnet test` tùy hướng), web (`npm run lint`, `npm test`, `npm run build`).
- Deploy khi push `main`: `cloudflare/wrangler-action` cho cả web và Worker. Secret `CLOUDFLARE_API_TOKEN` để trong GitHub Secrets.
- Fly.io: `flyctl deploy`; Railway: deploy từ repo hoặc Railway CLI.

## 9. Việc cần làm nếu chọn FastAPI trên Cloudflare

1. Chạy spike (mục 6), ghi số đo vào report này.
2. Brainstorming rồi spec ở `docs/superpowers/specs/` (đổi kiến trúc API, bỏ `apps/api` .NET).
3. Plan, rồi TDD theo workflow Superpowers: viết test endpoint (pytest + client ASGI) trước khi thêm slice.
4. Cập nhật `AGENTS.md`: Map, Commands, Conventions, Gotchas (các mục .NET, `Directory.Packages.props`, `RollForward`, `nuget.config` sẽ không còn đúng).
5. Thêm workflow GitHub Actions.

## 10. Điều chưa biết

- Giá và giới hạn hiện tại của Workers Free/Paid, D1, Cron; Cloudflare Containers GA hay chưa.
- Hiệu năng thực của Pyodide với HTML của OpenRouter/OpenCode.
- Con số $1 hay $5 của gói Free Railway.
- Các hạng mục ngoài phạm vi hiện tại trong `AGENTS.md` (Artificial Analysis, Star History, arena.ai bị Cloudflare chặn 403) có thể gặp vấn đề khác khi gọi từ Workers.

## Nguồn

- [Python Workers are now generally available](https://blog.cloudflare.com/python-workers-ga/)
- [Cloudflare Workers: Python](https://developers.cloudflare.com/workers/languages/python/)
- [FastAPI on Python Workers](https://developers.cloudflare.com/workers/languages/python/packages/fastapi)
- [Python Workers redux: fast cold starts, packages, and a uv-first workflow](https://blog.cloudflare.com/python-workers-advancements)
- [Cloudflare Python Workers GA (InfoQ)](https://infoq.com/news/2026/09/cloudflare-python-workers-ga)
- [Building a freelance platform on Cloudflare Workers: the good, the bad, and the Pyodide (DEV)](https://dev.to/aiomniu/building-a-freelance-platform-on-cloudflare-workers-the-good-the-bad-and-the-pyodide-nm3)
- [Railway docs: free plan](https://docs.railway.com/pricing/free-plan)
- [Railway docs: free trial](https://docs.railway.com/pricing/free-trial)
- [Railway vs Fly.io: Pricing, Reliability, and Production Tradeoffs](https://render.com/articles/railway-vs-fly-io)
- [Fly.io vs Railway: choosing a modern PaaS for 2026 (DEV)](https://dev.to/pickuma/flyio-vs-railway-choosing-a-modern-paas-for-2026-58m1)
- [Deploying a .NET Core API for free in 2026 (DEV)](https://dev.to/preeti_islur_08045d6b7089/deploying-a-net-core-api-for-free-in-2026-railway-vs-render-vs-flyio-vs-cloudflare-tunnel-1lhk)
- [Cloudflare Pages vs Vercel (SpeedVitals)](https://speedvitals.com/blog/cloudflare-pages-vs-vercel/)
- [Cloudflare Pages vs Netlify vs Vercel (Bejamas)](https://bejamas.com/compare/cloudflare-pages-vs-netlify-vs-vercel)
