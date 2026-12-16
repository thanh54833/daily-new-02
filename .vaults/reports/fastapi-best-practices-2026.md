# FastAPI best practices (2026) cho API leaderboard chạy trên Cloudflare Python Workers

> Ngày tổng hợp: 2026-12-16
> Nguồn: docs chính thức FastAPI và Cloudflare, repo [zhanymkanov/fastapi-best-practices](https://github.com/zhanymkanov/fastapi-best-practices), cùng một số bài blog/DEV. Mình **chỉ đọc đoạn trích từ kết quả tìm kiếm, chưa mở từng bài đầy đủ**. Mục nào là suy luận của mình thì có ghi "(suy luận)".
> Bổ trợ cho [fastapi-cloudflare-python-workers-2026.md](./fastapi-cloudflare-python-workers-2026.md). Chưa chọn xong hướng A (FastAPI), B (Hono/TS) hay C (.NET Containers); report này dùng nếu chọn A.

## 1. Cấu trúc dự án

- Nhất quán và dễ đoán quan trọng hơn một layout "đúng" duy nhất (zhanymkanov). Monolith nên chia theo **domain** dưới `src/`; chia theo loại file (crud/routers/models) hợp microservice hoặc dự án nhỏ.
- Mỗi domain/feature có `router.py`, `schemas.py` (Pydantic), `service.py`, `dependencies.py`, `exceptions.py`, `config.py` khi cần. Nhiều bài khác dùng Router / Service / Repository.
- Khớp với repo hiện tại (vertical slice `Features/<Feature>`), (suy luận) nên giữ cấu trúc theo feature:

```
apps/api/
├─ pyproject.toml            # uv, ruff, pytest; requires-python >= 3.12
├─ wrangler.jsonc            # binding D1, cron triggers, secrets
├─ src/api/
│  ├─ main.py                # tạo FastAPI app, lifespan, đăng ký router dưới /api
│  ├─ config.py              # settings từ env/bindings
│  ├─ errors.py              # exception handler -> Problem Details
│  └─ features/
│     ├─ leaderboards/       # router.py, schemas.py, service.py, store.py (D1), source.py (Protocol)
│     ├─ openrouter/         # source.py (parser)
│     └─ opencode/ ...       # mỗi nguồn một thư mục
└─ tests/                    # fixtures HTML giữ nguyên từ bản .NET
```

## 2. Routing và dependency injection

- Một `APIRouter` cho mỗi feature, gắn vào app bằng `include_router(..., prefix="/api")`. Tương ứng `Map<Feature>Endpoints()` bên .NET.
- Dùng `Depends` cho kết nối DB, auth, config, service. Sub-dependency được cache theo request: dùng chung ở nhiều dependency thì chỉ chạy một lần.
- Chia dependency nhỏ, xâu chuỗi được; tránh dependency "thần" làm mọi thứ.
- Trong test, thay thế bằng `app.dependency_overrides`.
- Nguồn dữ liệu (`ILeaderboardSource` bên .NET) tương ứng một `typing.Protocol`; đăng ký danh sách nguồn một chỗ (như `LeaderboardServices.AddLeaderboards`).

## 3. Async

- Route và dependency chạm I/O nên `async def`; gọi `httpx.AsyncClient` thay `requests`.
- Việc đồng bộ/blocking phải chạy trong thread pool. **Trên Python Workers (suy luận):** `threading`/`multiprocessing` không hoạt động (giới hạn WASM, xem report Cloudflare), nên không dựa vào thread pool; chỉ viết code async thuần và dùng `fetch`/client async.
- Parse HTML lớn là việc tốn CPU (không phải I/O); cần đo (xem mục 8).

## 4. Schema, validation và response

- Pydantic v2 cho request/response. Khai báo `response_model` (hoặc kiểu trả về) cho mọi endpoint để lọc field và sinh OpenAPI.
- **Lỗi hay gặp:** endpoint chạy tốt ở dev rồi trả 500 khi dữ liệu DB hoặc model đổi, vì `ResponseValidationError`. Cách sửa: so dữ liệu thật với `response_model`. Nên có handler cho lỗi này để lỗi nhất quán (suy luận).
- **D1/Pyodide:** `NULL` từ D1 có thể thành dict rỗng sau `.to_py()` (từ một blog cá nhân). Chuẩn hóa dữ liệu ở lớp store trước khi vào schema, và viết test cho cột `NULL`.

## 5. Xử lý lỗi

- Dùng **RFC 9457 Problem Details** (`application/problem+json`): `type`, `title`, `status`, `detail`, `instance`; thêm trường mở rộng như `trace_id`. Tương đương `GlobalExceptionHandler` + ProblemDetails bên .NET.
- Trả mã HTTP thật, không bọc mọi thứ trong 200.
- Đăng ký handler cho `RequestValidationError`, `ResponseValidationError` và lỗi miền (ví dụ cooldown refresh). Có sẵn thư viện `fastapi-problem-details`, nhưng cần kiểm tra nó chạy được trên Pyodide trước khi dùng (suy luận); không thì tự viết, rất ngắn.

## 6. Lifespan, cấu hình, bí mật

- Dùng `lifespan` để khởi tạo/dọn tài nguyên dùng chung; session theo request thì dùng dependency.
- **Trên Workers (suy luận):** binding (`env.DB`, secret) chỉ có trong ngữ cảnh request/handler của Worker, nên truyền `env` vào app/dependency thay vì khởi tạo ở import-time. Cần xác nhận cách làm trong ví dụ `03-fastapi` và `04-query-d1`.
- Secret: `wrangler secret put` hoặc biến môi trường, không commit (giữ quy ước hiện có).
- Cấu hình gom ở `config.py` (Pydantic Settings nếu chạy được trên Pyodide).

## 7. Kiểm thử

- Theo docs FastAPI: `TestClient` bọc trong `with` để chạy lifespan (startup khi vào, shutdown khi ra). Đặt `dependency_overrides` **trước** khi vào khối `with TestClient(app)`.
- Test async: `httpx.AsyncClient` với `ASGITransport` và `pytest.mark.anyio`.
- Quy ước repo hiện tại: **test endpoint trước khi thêm slice**, test parser bằng fixture HTML (chụp lại khi site đổi giao diện), test host không scheduler và không mạng. Tương đương `ApiFactory` bên .NET: dựng app với dependency giả (D1 giả, nguồn giả).
- Chạy: `uv run pytest`, thêm `ruff check` và `ruff format --check` làm cổng chất lượng tương ứng warnings-as-errors bên .NET (suy luận).
- Test với binding D1 thật chỉ chạy được qua `pywrangler dev`/miniflare; chưa có ví dụ chính thức kết hợp FastAPI + D1 + test, nên phải tự ghép (xem nguồn D1 và FastAPI riêng lẻ).

## 8. Riêng cho Cloudflare Python Workers

- Khởi tạo bằng `uv` và `pywrangler`: `pywrangler init` tạo `pyproject.toml` (dev-dependency `workers-py`) và wrangler config; chạy dev bằng `uv run pywrangler dev`. Python >= 3.12; `fastapi` trong dependencies.
- D1: khai báo `d1_databases` trong wrangler config, tên binding khớp code (`DB` -> `env.DB.prepare(...)`). Có gói bên thứ ba `sqlalchemy-cloudflare-d1`; chưa đánh giá, và với 1 bảng snapshot đơn giản thì SQL thuần có thể đủ.
- Cron Triggers: đăng ký trong wrangler config, handler `scheduled` gọi cùng service ingest mà endpoint refresh dùng, để có một đường code duy nhất.
- Chỉ dùng gói pure-Python hoặc có wheel Pyodide. **Kiểm danh sách gói được hỗ trợ trước khi chọn thư viện parse HTML.**
- Giới hạn CPU của gói free là rủi ro chính; làm spike đo thời gian parse từng fixture (mục 6 của report Cloudflare).
- Ví dụ chính thức: [cloudflare/python-workers-examples](https://github.com/cloudflare/python-workers-examples) (có `03-fastapi`, `04-query-d1`).

## 9. Bảng đối chiếu .NET sang FastAPI

| .NET hiện tại | FastAPI trên Workers |
|---|---|
| `Map<Feature>Endpoints()` | `APIRouter` mỗi feature |
| Route group `api` | `include_router(prefix="/api")` |
| DI container | `Depends` |
| `GlobalExceptionHandler` + ProblemDetails | exception handler -> `application/problem+json` |
| `ILeaderboardSource` | `typing.Protocol` + danh sách nguồn |
| `LeaderboardScheduler` | Cron Trigger -> `scheduled` handler |
| `RefreshCooldown` (chỉ localhost) | cooldown lưu ở D1 + secret cho endpoint refresh |
| SQLite file | D1 |
| `CancellationToken` | không có tương đương trực tiếp; đặt timeout cho `httpx` (suy luận) |
| `ApiFactory`, xUnit | `TestClient`/`AsyncClient` + `pytest` |
| warnings là lỗi | `ruff` + (tùy chọn) kiểu kiểm tra như `pyright`/`mypy` |

## 10. Điều chưa biết hoặc chưa kiểm

- Chưa mở đầy đủ bài "2026 Guide" trên DEV và các bài cấu trúc dự án; mục cấu trúc dựa trên đoạn trích và repo zhanymkanov.
- Chưa có ví dụ chính thức kết hợp FastAPI + D1 + test.
- Chưa xác nhận: `fastapi-problem-details`, Pydantic Settings, và thư viện parse HTML có chạy trên Pyodide không.
- Chưa xác nhận cách truyền binding `env` vào dependency FastAPI trên Workers.
- Giới hạn CPU/giá của Workers vẫn cần đo và kiểm trên trang pricing chính thức.

## Nguồn

- [zhanymkanov/fastapi-best-practices](https://github.com/zhanymkanov/fastapi-best-practices)
- [FastAPI best practices (Auth0)](https://auth0.com/blog/fastapi-best-practices/)
- [Production-ready FastAPI project structure, 2026 guide (DEV)](https://dev.to/datanestdigital/production-ready-fastapi-project-structure-2026-guide-b1g)
- [Layered architecture + dependency injection for FastAPI (DEV)](https://dev.to/markoulis/layered-architecture-dependency-injection-a-recipe-for-clean-and-testable-fastapi-code-3ioo)
- [FastAPI: Testing lifespan dependencies](https://fastapi.tiangolo.com/advanced/testing-lifespan/)
- [FastAPI: Testing events](https://fastapi.tiangolo.com/advanced/testing-events/)
- [FastAPI: Async tests](https://fastapi.tiangolo.com/advanced/async-tests/)
- [RFC 9457: Problem Details for HTTP APIs](https://www.rfc-editor.org/rfc/rfc9457)
- [fastapi-problem-details (danh mục)](https://awesome.ecosyste.ms/projects/github.com%2Fg0di%2Ffastapi-problem-details)
- [FastAPI ResponseValidationError fix](https://www.technetexperts.com/fastapi-responsevalidationerror-fix/)
- [Cloudflare: FastAPI on Python Workers](https://developers.cloudflare.com/workers/languages/python/packages/fastapi)
- [Cloudflare: Query D1 from Python Workers](https://developers.cloudflare.com/d1/examples/query-d1-from-python-workers/)
- [Cloudflare: Python Workers packages](https://developers.cloudflare.com/workers/languages/python/packages)
- [cloudflare/python-workers-examples (DeepWiki)](https://deepwiki.com/cloudflare/python-workers-examples)
- [sqlalchemy-cloudflare-d1](https://pypi.org/project/sqlalchemy-cloudflare-d1/)
