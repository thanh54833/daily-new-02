# Dashboard metric OpenCode

Ngày: 2026-12-15  
Trạng thái: Thanh duyệt ngày 2026-12-15 và yêu cầu implement.

Ghi chú runtime: spec gốc chọn .NET 10 LTS. Máy dev chỉ có SDK 11.0.100, và cài SDK 10 không thực hiện được trong phiên này, nên project target `net11.0`.

## Mục tiêu

Một web nội bộ để thu metric trang chủ [OpenCode Data](https://opencode.ai/data/) và xem lại. Bản đầu chỉ nguồn OpenCode. Nguồn khác sau này cắm thêm adapter, không đổi schema lưu.

Thành công khi người dùng bấm **Thu thập**, thấy đủ 9 khối metric của trang chủ, tải lại trang vẫn còn dữ liệu, thu lần nữa thì chọn được lần cũ, và một lần thu lỗi không thêm snapshot cũng không xóa dữ liệu đang xem.

## Đã chốt

- Cách lưu: snapshot JSON (phương án A).
- `apps/api`: ASP.NET Core trên .NET 11 (SDK 11.0.100 đang có trên máy). .NET 10 LTS là lựa chọn ban đầu; xem ghi chú runtime ở đầu file.
- `apps/web`: React 19 + TypeScript, Vite. Biểu đồ dùng Recharts.
- SQLite, file mặc định `apps/api/data/daily.db`, tính từ thư mục gốc repo.
- Chỉ `https://opencode.ai/data/index.json`. Không crawl trang lab, model, compare.
- Làm mới bằng nút **Thu thập**. Không có job nền. Không tự retry.
- UI tiếng Việt.
- Solution `daily-new.sln` ở root repo.

## Ngoài phạm vi

- Benchmarks và Model Speed trên HTML trang chủ (không có trong `index.json`).
- Trang lab, model, compare.
- Đăng nhập, phân quyền.
- Postgres, Docker, OpenTelemetry, rate limit.
- Implement nguồn thứ hai. Chỉ có interface adapter và một adapter OpenCode.
- Ghi đè snapshot. Mỗi lần thu thành công là một dòng mới, kể cả khi payload trùng lần trước.

## Kiến trúc

```
apps/api/
  src/Daily.Api/            HTTP, Problem Details, CORS
  src/Daily.Application/    collect, đọc snapshot, validator, map DTO
  src/Daily.Domain/         Source, Snapshot
  src/Daily.Infrastructure/ SQLite, HTTP client OpenCode
  tests/Daily.Api.Tests/
apps/web/
  src/                      dashboard
  e2e/                      Playwright
```

Dependency hướng vào trong: Api → Application → Domain. Infrastructure implement port của Application.

Port:

- `IOpenCodeClient`: tải body thô từ URL cấu hình.
- `ISnapshotStore`: thêm snapshot, lấy latest, lấy theo id, liệt kê theo thời gian giảm dần.
- `ICollectGate`: cho phép một lần thu tại một thời điểm trong process.

Luồng thu:

1. `POST /api/sources/opencode/collect` xin gate. Đang có lần thu khác thì `409`, không gọi mạng.
2. Client tải `index.json`, timeout 30 giây.
3. Validator kiểm tra JSON. Fail thì không ghi.
4. Store ghi một dòng trong một transaction SQLite.
5. Gate nhả trong `finally`.

Luồng xem: API đọc payload đã lưu, map sang DTO. Web không parse JSON gốc.

## SQLite

Chạy script lúc khởi động (`CREATE TABLE IF NOT EXISTS`). Không dùng EF.

```sql
CREATE TABLE sources (
  id INTEGER PRIMARY KEY,
  key TEXT NOT NULL UNIQUE,
  display_name TEXT NOT NULL
);

CREATE TABLE snapshots (
  id INTEGER PRIMARY KEY,
  source_id INTEGER NOT NULL REFERENCES sources(id),
  collected_at TEXT NOT NULL,
  upstream_updated_at TEXT NOT NULL,
  summary TEXT NOT NULL,
  payload TEXT NOT NULL
);

CREATE INDEX ix_snapshots_source_collected
  ON snapshots (source_id, collected_at DESC);
```

`collected_at` và `upstream_updated_at` là chuỗi ISO-8601 UTC. `payload` là JSON gốc, không chỉnh field.

Khởi động seed nguồn `opencode` / `OpenCode` nếu chưa có.

## Validator

Thiếu key, sai kiểu, hoặc phần tử thiếu field bắt buộc thì cả lần thu fail. Mảng rỗng là hợp lệ. Field thừa được giữ trong `payload` và bỏ qua khi map DTO.

| Khối | Bắt buộc |
| --- | --- |
| `updatedAt`, `summary` | string |
| `leaderboard.pastWeek`, `leaderboard.pastDay` | array |
| `dailyTokens`, `dailyUniqueUsers`, `weeklyTokens`, `weeklyUniqueUsers`, `weeklyRetention`, `sessionCost`, `tokenPricesUsdPer1M`, `cacheRatio`, `marketShare`, `weeklyMarketShare`, `countries` | array |

Phần tử:

- Leaderboard tuần: `rank`, `model`, `name`, `lab`, `page`, `tokens`, `changePercent` (`number` hoặc `null`).
- Leaderboard ngày: cùng các field trên trừ `changePercent`. Thiếu `changePercent` là hợp lệ. Có thì phải là `number` hoặc `null`.
- Chuỗi thời gian token và user: `date` (string), `total` (number), `models` (object mà mỗi value là number).
- Retention: `rank`, `model`, `name`, `page`, `retentionPercent`, `eligibleUserWeeks`, `retainedUserWeeks`.
- Session cost: `model`, `costPerSessionUsd`, `tokensPerSession`.
- Giá token: `model`, `input`, `output`, `cachedInput`.
- Cache: `model`, `cachedInputPercent`, `cachedInputTokens`, `uncachedInputTokens`.
- Market share ngày và tuần: `date`, `tokens`, `labs[]` với `lab`, `tokens`, `sharePercent`.
- Quốc gia: `rank`, `country`, `tokens`, `sharePercent`.

`page` ở root JSON không bắt buộc. Thiếu thì DTO để chuỗi rỗng.

## Số trên API

Mọi số đếm token (`tokens`, `total`, value trong `models`, `eligibleUserWeeks`, `retainedUserWeeks`, `tokensPerSession`, `cachedInputTokens`, `uncachedInputTokens`) là chuỗi số nguyên thập phân, không dấu, không scientific notation. Parser đọc các số này từ text JSON, không qua `double`, vì token thực tế lớn hơn `Number.MAX_SAFE_INTEGER`. Phần trăm, giá USD và `changePercent` là JSON number. `changePercent` có thể `null`.

Ngày giữ nguyên chuỗi upstream (`YYYY-MM-DD` hoặc timestamp `updatedAt`), không đổi múi giờ.

## HTTP API

Base path nguồn OpenCode: `/api/sources/opencode`.

`POST /collect` → `201`

```json
{ "id": 1, "collectedAt": "2026-12-15T05:00:00.000Z", "upstreamUpdatedAt": "2026-12-15T04:11:00.000Z", "summary": "..." }
```

`GET /snapshots/latest` → `200`. Chưa có dòng thì `{ "snapshot": null }`.

`GET /snapshots?limit=20` → `200` mảng tóm tắt `{ id, collectedAt, upstreamUpdatedAt, summary }`, mới nhất trước. `limit` mặc định 20, tối đa 100. Ngoài 1–100 thì `400`.

`GET /snapshots/{id}` → `200` snapshot đầy đủ, hoặc `404`.

Snapshot đầy đủ:

```json
{
  "id": 1,
  "collectedAt": "...",
  "upstreamUpdatedAt": "...",
  "summary": "...",
  "page": "https://opencode.ai/data/",
  "leaderboard": { "pastWeek": [], "pastDay": [] },
  "dailyTokens": [],
  "weeklyTokens": [],
  "dailyUniqueUsers": [],
  "weeklyUniqueUsers": [],
  "weeklyRetention": [],
  "sessionCost": [],
  "tokenPricesUsdPer1M": [],
  "cacheRatio": [],
  "marketShare": [],
  "weeklyMarketShare": [],
  "countries": []
}
```

Lỗi dùng `application/problem+json`: `type`, `title`, `status`, `detail`, `requestId`.

| Tình huống | Status |
| --- | --- |
| `limit` hoặc id không phải số hợp lệ | 400 |
| Đang có lần thu khác | 409 |
| JSON hỏng hoặc thiếu field | 422 |
| Mạng, timeout, HTTP không 2xx từ OpenCode | 502 |
| SQLite lỗi | 500 |
| Không có snapshot id | 404 |

Log JSON một dòng, có `requestId`. CORS cho origin trong cấu hình.

## Cấu hình

| Biến | Mặc định |
| --- | --- |
| `SQLITE_PATH` | `apps/api/data/daily.db` |
| `OPENCODE_DATA_URL` | `https://opencode.ai/data/index.json` |
| `CORS_ORIGIN` | `http://localhost:5173` |
| `ASPNETCORE_URLS` | `http://localhost:5080` |

Thiếu biến thì dùng mặc định. Không fail-fast vì bản này chạy local. `.env.example` liệt kê đủ bốn biến. Đường dẫn `SQLITE_PATH` tương đối được ghép với thư mục gốc repo: thư mục cha gần nhất của content root mà trong đó có cả `apps/api` và `apps/web`. Không tìm thấy thì ghép với thư mục làm việc hiện tại. Web dùng `VITE_API_BASE_URL`, mặc định `http://localhost:5080`.

Sau `201`, web gọi `GET /snapshots/{id}` với `id` vừa trả về và chuyển view sang snapshot đó.

## Web

Một trang. Đầu trang: summary, thời điểm OpenCode cập nhật, thời điểm thu, select các lần thu, nút **Thu thập**.

Chín khối:

1. Bảng xếp hạng, toggle tuần qua / hôm qua. Ô `%` của hôm qua trống khi không có `changePercent`.
2. Token theo model, toggle ngày / tuần: cột chồng Recharts và bảng số.
3. User duy nhất, toggle ngày / tuần.
4. Retention tuần.
5. Giá mỗi session.
6. Giá mỗi 1M token: input, output, cached input.
7. Tỷ lệ cache.
8. Thị phần lab, toggle ngày / tuần.
9. Quốc gia: đủ mọi dòng trong snapshot, ô tìm theo mã nước (không phân biệt hoa thường), sắp theo `rank` tăng dần.

Token hiển thị từ chuỗi số qua `bigint`. Ngưỡng rút gọn, một chữ số thập phân: ≥ 10^12 là T, ≥ 10^9 là B, ≥ 10^6 là M. Dưới 10^6 hiện số nguyên có phân cách hàng nghìn. Phần trăm và USD hiện đúng số API trả.

Trạng thái:

- Chưa có snapshot: trang trống, chữ hướng dẫn, nút thu.
- Đang thu: nút khóa, chữ "Đang thu thập".
- Thu lỗi: banner `detail` từ Problem Details. Snapshot đang xem giữ nguyên.
- Đang xem lần cũ: nút thu vẫn tạo lần mới, rồi chuyển view sang lần vừa thu.

## Test

Coverage line và branch ≥ 96% trên `apps/api` và `apps/web`, đo cả hai. Không exclude file để lấy số. Code generate nếu có phải ghi lý do trong spec implement, không trong spec này vì chưa có file generate.

API, test thật với SQLite file tạm và `HttpMessageHandler` giả:

- Thiếu từng khối bắt buộc thì không insert.
- `changePercent` null, mảng rỗng, `pastDay` không có `changePercent`, field thừa vẫn lưu được payload gốc.
- Token lớn hơn `Number.MAX_SAFE_INTEGER` ra chuỗi đúng từng chữ số.
- Thu thành công insert đúng một dòng và trả `201`.
- Lỗi mạng, HTTP 500, timeout, JSON hỏng: zero dòng mới, status đúng bảng trên.
- Hai request thu chồng nhau: một `201`, một `409`, đúng một dòng.
- Latest rỗng là `200` và `snapshot: null`.
- Id không có là `404`.
- `limit` 0, 101, mặc định 20, và thứ tự mới nhất trước.

Web (Vitest + Testing Library):

- Trang trống.
- Bấm thu thập gọi POST rồi hiện đủ 9 khối từ fixture.
- Đổi toggle ngày/tuần và tuần/hôm qua đổi đúng series.
- Tìm mã nước lọc bảng.
- Lỗi thu thập giữ nguyên bảng đang hiện.
- Format token: `0` → `0`; `999999` → `999,999`; `1000000` → `1.0M`; `1000000000` → `1.0B`; `1000000000000` → `1.0T`; một số lớn hơn 2^53−1 giữ đúng từng chữ số trước khi rút gọn.

Playwright: API trỏ `OPENCODE_DATA_URL` vào fixture local. Mở dashboard trống, bấm thu, thấy hàng đầu leaderboard và biểu đồ token, đổi toggle tuần.

## Kiểm chứng khi implement

Lint, format, type-check, test coverage API và web, rồi Playwright. Chưa chạy pass thì không báo xong.
