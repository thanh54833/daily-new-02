# Leaderboard Hub Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Trang tổng quan hiển thị top N của các bảng xếp hạng (OpenCode Data, OpenRouter), dữ liệu do API .NET lấy theo lịch và lưu snapshot vào SQLite.

**Architecture:** Mỗi nguồn cài `ILeaderboardSource` (thư mục `Features/<Source>`); `IngestionRunner` gọi nguồn, cô lập lỗi và ghi snapshot; `BackgroundService` chạy theo chu kỳ từng nguồn; endpoint đọc snapshot thành công gần nhất kèm trạng thái ok/stale/error/empty; web hiển thị lưới thẻ.

**Tech Stack:** .NET 10 Minimal API, EF Core SQLite, AngleSharp, xUnit v3 + WebApplicationFactory; React 19 + TanStack Query + Vitest.

**Spec:** `docs/superpowers/specs/2026-12-16-leaderboard-hub-design.md`

## Global Constraints
- Package version chỉ khai báo trong `apps/api/Directory.Packages.props`; warnings là lỗi (không tắt analyzer); truyền `CancellationToken`; lỗi trả ProblemDetails.
- Mỗi feature API: thư mục `src/Api/Features/<Feature>` có `<Feature>Endpoints.cs` với `Map<Feature>Endpoints()`, đăng ký trong `Program.cs` dưới group `api`.
- Viết test trước (TDD). Test API dùng `WebApplicationFactory`; parser test dùng fixture lưu trong repo, **không gọi mạng**.
- Web: dùng token/class có sẵn của `DESIGN.md` (`src/index.css`), không thêm màu/font; query test theo role/label; component thuần (React Compiler bật).
- Stale = snapshot thành công cuối cũ hơn 2× chu kỳ nguồn. Giữ 30 ngày snapshot. DB ở `apps/api/data/leaderboard.db` (đã gitignore bởi `*.db`; thêm `apps/api/data/` nếu thiếu).
- Endpoint refresh tay: chỉ localhost, cooldown 1 phút/nguồn.
- Màu cam "net" chỉ cho lỗi/stale. Không bịa dữ liệu khi parse hỏng.
- Commit chỉ khi người dùng cho phép (repo dùng `make pc`); các bước "Checkpoint" bên dưới là điểm dừng để hỏi/commit.
- Verify xong mới báo xong: API `dotnet test` (trong `apps/api`); Web `npm run lint`, `npm test`, `npm run build` (trong `apps/web`); `npx impeccable detect apps/web/src`.

## Review Focus
- Nguồn trả 0 entry → coi là lỗi parse (snapshot error), không lưu bảng rỗng như thành công (Task 2).
- OpenRouter đổi tên cột/số dòng → lỗi, không hiện số đoán (Task 4).
- Lấy lỗi sau khi từng thành công → thẻ vẫn hiện dữ liệu cũ kèm trạng thái error/stale (Task 2, 6).
- `POST refresh` liên tiếp trong 1 phút → 429; từ IP không phải loopback → 403; nguồn không tồn tại → 404 (Task 6).
- `value` null (không đọc được số) → web hiện "—", không "NaN"/"0" (Task 8).
- Board key không tồn tại → 404 ProblemDetails (Task 6).

---

### Task 1: Lưu trữ snapshot (SQLite)

**Files:**
- Modify: `apps/api/Directory.Packages.props`, `apps/api/src/Api/Api.csproj`, `apps/api/tests/Api.Tests/Api.Tests.csproj`
- Create: `apps/api/src/Api/Features/Leaderboards/Storage/LeaderboardDb.cs`, `.../Storage/SnapshotStore.cs`
- Test: `apps/api/tests/Api.Tests/Leaderboards/SnapshotStoreTests.cs`

**Interfaces:**
- Produces:
  ```csharp
  namespace Api.Features.Leaderboards;
  public sealed record BoardEntry(int Rank, string Name, double? Value, string Unit, IReadOnlyDictionary<string,string> Extra);
  public enum SnapshotStatus { Ok, Error }
  public sealed record StoredSnapshot(long Id, string SourceId, string BoardKey, DateTimeOffset FetchedAt, SnapshotStatus Status, string? Error, IReadOnlyList<BoardEntry> Entries);
  public sealed class SnapshotStore(IDbContextFactory<LeaderboardDb> dbFactory)
  {
      Task SaveOkAsync(string sourceId, string boardKey, DateTimeOffset at, IReadOnlyList<BoardEntry> entries, CancellationToken ct);
      Task SaveErrorAsync(string sourceId, string boardKey, DateTimeOffset at, string error, CancellationToken ct);
      Task<StoredSnapshot?> LatestAsync(string boardKey, SnapshotStatus status, CancellationToken ct); // gần nhất theo FetchedAt
      Task<DateTimeOffset?> LastFetchAsync(string sourceId, CancellationToken ct);                       // mọi status
      Task<int> PruneAsync(DateTimeOffset olderThan, CancellationToken ct);
  }
  ```
  `LeaderboardDb : DbContext` có `DbSet<SnapshotRow>`, `DbSet<EntryRow>` (Entry lưu `Extra` dạng JSON string); đăng ký `AddDbContextFactory<LeaderboardDb>` với connection string `Leaderboard:ConnectionString` (mặc định `Data Source=data/leaderboard.db`), `EnsureCreated` khi khởi động (thư mục `data/` được tạo tự động). Thêm `<InternalsVisibleTo>` hoặc public để test tạo `LeaderboardDb` trên SQLite in-memory.

- [ ] **Step 1:** Thêm `Microsoft.EntityFrameworkCore.Sqlite` (bản 10.0.x mới nhất) và `AngleSharp` vào `Directory.Packages.props`, tham chiếu trong `Api.csproj`. Chạy `dotnet build` trong `apps/api`, kỳ vọng build sạch.
- [ ] **Step 2: Viết test thất bại** trong `SnapshotStoreTests` (SQLite in-memory, mỗi test một connection mở): `SaveOk_then_Latest_returns_entries_with_extra`, `Latest_Ok_ignores_newer_Error_snapshot` (lưu Ok lúc t1, Error lúc t2 → `LatestAsync(key, Ok)` trả bản t1, `LatestAsync(key, Error)` trả bản t2), `LastFetch_considers_any_status`, `Prune_deletes_snapshots_and_entries_older_than_cutoff` (trả số snapshot bị xoá; entry của chúng cũng mất).
- [ ] **Step 3:** Chạy `dotnet test --filter SnapshotStoreTests`, kỳ vọng FAIL (không biên dịch/chưa có type).
- [ ] **Step 4:** Cài đặt entity + `SnapshotStore` như Interfaces; `Latest` sắp theo `FetchedAt` giảm dần.
- [ ] **Step 5:** `dotnet test`, kỳ vọng toàn bộ PASS.
- [ ] **Step 6: Checkpoint** (commit nếu được phép): `feat(api): snapshot storage`.

### Task 2: Lõi nguồn và IngestionRunner

**Files:**
- Create: `.../Leaderboards/ILeaderboardSource.cs`, `.../Leaderboards/IngestionRunner.cs`, `.../Leaderboards/BoardStatus.cs`
- Test: `apps/api/tests/Api.Tests/Leaderboards/IngestionRunnerTests.cs`

**Interfaces:**
- Consumes: `SnapshotStore`, `BoardEntry` (Task 1).
- Produces:
  ```csharp
  public sealed record BoardInfo(string Key, string Title);                // Key dạng "sourceId/boardId"
  public sealed record BoardResult(string BoardKey, IReadOnlyList<BoardEntry> Entries);
  public sealed class SourceParseException(string message) : Exception(message);
  public interface ILeaderboardSource
  {
      string Id { get; }  string DisplayName { get; }  TimeSpan Interval { get; }
      IReadOnlyList<BoardInfo> Boards { get; }
      Task<IReadOnlyList<BoardResult>> FetchAsync(CancellationToken ct);
  }
  public sealed class IngestionRunner(SnapshotStore store, TimeProvider clock, ILogger<IngestionRunner> log)
  {
      Task RunAsync(ILeaderboardSource source, CancellationToken ct);   // không bao giờ ném (trừ huỷ)
  }
  public enum BoardState { Empty, Ok, Stale, Error }
  public static class BoardStatus { public static BoardState Compute(StoredSnapshot? lastOk, StoredSnapshot? lastError, TimeSpan interval, DateTimeOffset now); }
  ```
  Quy tắc `Compute`: không có snapshot nào → Empty; `lastError` mới hơn `lastOk` (hoặc không có lastOk) → Error; còn lại, `now - lastOk.FetchedAt > 2*interval` → Stale; ngược lại Ok.

- [ ] **Step 1: Viết test thất bại** `IngestionRunnerTests` (fake source + store trên SQLite in-memory + `FakeTimeProvider`; cần `Microsoft.Extensions.TimeProvider.Testing` trong Directory.Packages.props): `Success_saves_ok_snapshot_per_board`; `Source_throws_saves_error_for_every_declared_board_and_does_not_throw`; `Zero_entries_is_treated_as_parse_error`; `Board_missing_from_result_is_saved_as_error`; `Cancellation_propagates`. Và `BoardStatusTests` bảng giá trị cho 4 trạng thái, gồm ranh giới đúng 2× interval = Ok, hơn 2× = Stale.
- [ ] **Step 2:** `dotnet test --filter "IngestionRunnerTests|BoardStatusTests"` → FAIL.
- [ ] **Step 3:** Cài đặt như Interfaces. Thông báo lỗi lưu là `ex.Message` (cắt 500 ký tự); log warning.
- [ ] **Step 4:** Chạy lại → PASS; `dotnet test` toàn bộ PASS.
- [ ] **Step 5: Checkpoint:** `feat(api): leaderboard source core`.

### Task 3: Nguồn OpenCode Data (JSON)

**Files:**
- Create: `.../Features/OpenCode/OpenCodeSource.cs`, `apps/api/tests/Api.Tests/Fixtures/opencode-index.json`
- Test: `apps/api/tests/Api.Tests/OpenCode/OpenCodeSourceTests.cs`

**Interfaces:**
- Consumes: `ILeaderboardSource`, `BoardResult`, `SourceParseException`.
- Produces: `public sealed class OpenCodeSource(HttpClient http) : ILeaderboardSource` với `Id = "opencode"`, `Interval = 3h`, boards `opencode/top-models-week` ("Top models by tokens, past 7 days") và `opencode/top-models-day`; `public static IReadOnlyList<BoardResult> Parse(string json)`.

- [ ] **Step 1:** Lưu fixture: `curl -sL -A "Mozilla/5.0" https://opencode.ai/data/index.json` → `Fixtures/opencode-index.json` (cắt còn `leaderboard`, `updatedAt` nếu quá lớn); copy ra output trong csproj test (`<None Update="Fixtures/**" CopyToOutputDirectory="PreserveNewest" />`).
- [ ] **Step 2: Test thất bại:** `Parse_fixture_returns_two_boards_with_ranked_entries` (entry đầu của week: `Rank=1`, `Unit="tokens"`, `Value` là số > 0, `Extra["lab"]` có, `Extra["changePercent"]` có ở week và không có ở day); `Parse_throws_SourceParseException_when_leaderboard_missing`; `FetchAsync_requests_https://opencode.ai/data/index.json` (HttpMessageHandler giả).
- [ ] **Step 3:** Chạy → FAIL.
- [ ] **Step 4:** Cài đặt `Parse` bằng `System.Text.Json` (`JsonDocument`); trường `tokens` là số hoặc chuỗi thì chuẩn hoá về `double?`, không đọc được → `Value=null`. Giữ chuỗi gốc ở `Extra["raw"]` khi `Value` null.
- [ ] **Step 5:** `dotnet test` → PASS.
- [ ] **Step 6: Checkpoint:** `feat(api): opencode source`.

### Task 4: Nguồn OpenRouter (HTML)

**Files:**
- Create: `.../Features/OpenRouter/OpenRouterSource.cs`, `apps/api/tests/Api.Tests/Fixtures/openrouter-rankings.html`
- Test: `apps/api/tests/Api.Tests/OpenRouter/OpenRouterSourceTests.cs`

**Interfaces:**
- Produces: `public sealed class OpenRouterSource(HttpClient http) : ILeaderboardSource`, `Id="openrouter"`, `Interval=6h`, một board `openrouter/top-models` ("Top Models"); `public static IReadOnlyList<BoardResult> Parse(string html)` dùng AngleSharp.

- [ ] **Step 1:** Lưu fixture từ `https://openrouter.ai/rankings` (cắt bớt script nếu >1MB, giữ các `<table>`). Bảng đầu có tiêu đề `Rank | Model | Author | tokens processed | Change | …`, dòng mẫu: `1 | DeepSeek V4.1 Flash 1017 | deepseek | 84.6T tokens | +17%`.
- [ ] **Step 2: Test thất bại:** `Parse_fixture_returns_top_models` (10 entry, rank 1..10 liên tục, `Name` không chứa dãy số đuôi rác nếu cell có phần phụ — chọn text của phần tử tên model; `Extra["author"]`, `Extra["change"]`); `Value` đổi `84.6T tokens` → `84.6e12` với `Unit="tokens"` (hỗ trợ hậu tố K/M/B/T); `Parse_throws_when_header_row_changes` (đổi `Rank` thành `#` trong HTML → `SourceParseException`); `Parse_throws_when_fewer_than_10_rows`.
- [ ] **Step 3:** Chạy → FAIL.
- [ ] **Step 4:** Cài đặt: chọn bảng đầu tiên có tiêu đề cột đầu 4 đúng `Rank`,`Model`,`Author`, cột 4 chứa `tokens`; xác thực số dòng ≥ 10; mọi sai lệch ném `SourceParseException` với mô tả cột/số dòng tìm thấy. Parser số dùng một hàm `TokenCount.TryParse(string, out double)` đặt chung (`Leaderboards/TokenCount.cs`, có test riêng) để dùng lại cho nguồn sau.
- [ ] **Step 5:** `dotnet test` → PASS.
- [ ] **Step 6: Checkpoint:** `feat(api): openrouter source`.

### Task 5: Scheduler và đăng ký DI

**Files:**
- Create: `.../Leaderboards/LeaderboardScheduler.cs`, `.../Leaderboards/LeaderboardServices.cs`
- Modify: `apps/api/src/Api/Program.cs`, `apps/api/src/Api/appsettings.json`
- Test: `apps/api/tests/Api.Tests/Leaderboards/LeaderboardSchedulerTests.cs`

**Interfaces:**
- Produces: `public sealed class LeaderboardScheduler(IEnumerable<ILeaderboardSource> sources, IngestionRunner runner, SnapshotStore store, TimeProvider clock) : BackgroundService`; `public Task TickAsync(CancellationToken ct)` chạy một vòng: với mỗi nguồn đến hạn (`LastFetchAsync` null hoặc `now - last >= Interval`) gọi `runner.RunAsync`, rồi `store.PruneAsync(now - 30 days)`. `ExecuteAsync` gọi `TickAsync` ngay khi khởi động rồi lặp mỗi phút. `AddLeaderboards(this IServiceCollection, IConfiguration)` đăng ký DB factory, store, runner, `HttpClient` có `User-Agent` mô tả (`daily-new-leaderboard/1.0`) và timeout 30s cho từng nguồn, scheduler (tắt được bằng `Leaderboard:SchedulerEnabled=false`, test dùng cờ này). Chu kỳ nguồn ghi đè được ở `Leaderboard:Sources:<id>:IntervalMinutes`.

- [ ] **Step 1: Test thất bại:** `Tick_fetches_source_with_no_snapshot`, `Tick_skips_source_fetched_within_interval`, `Tick_fetches_again_after_interval`, `Tick_prunes_snapshots_older_than_30_days`.
- [ ] **Step 2:** Chạy → FAIL. **Step 3:** Cài đặt + `Program.cs` gọi `AddLeaderboards` và `EnsureCreated` lúc khởi động (tạo thư mục `data/`). **Step 4:** `dotnet test` → PASS; `dotnet run --project src/Api` rồi `curl localhost:5080/health` trả 200 và file `data/leaderboard.db` xuất hiện (dừng tiến trình bạn vừa chạy).
- [ ] **Step 5: Checkpoint:** `feat(api): leaderboard scheduler`.

### Task 6: Endpoints đọc và refresh

**Files:**
- Create: `.../Leaderboards/LeaderboardEndpoints.cs`
- Modify: `apps/api/src/Api/Program.cs` (thêm `api.MapLeaderboardEndpoints()`)
- Test: `apps/api/tests/Api.Tests/Leaderboards/LeaderboardEndpointsTests.cs`

**Interfaces:**
- Produces (JSON camelCase):
  - `GET /api/leaderboards` → `BoardCard[]` cho mọi board đã khai báo của mọi nguồn, mỗi cái có tối đa 10 entry.
  - `GET /api/leaderboards/{sourceId}/{boardId}` → `BoardCard` với toàn bộ entry; 404 ProblemDetails nếu không có board.
  - `POST /api/leaderboards/{sourceId}/refresh` → 200 `{ "boards": BoardCard[] }` sau khi chạy `IngestionRunner`; 404 nguồn lạ; 429 + `Retry-After` nếu trong 1 phút từ lần refresh tay trước; 403 nếu `RemoteIpAddress` không phải loopback.
  ```csharp
  public sealed record EntryDto(int Rank, string Name, double? Value, string Unit, IReadOnlyDictionary<string,string> Extra);
  public sealed record BoardCard(string Key, string SourceId, string SourceName, string Title, string State /* "empty"|"ok"|"stale"|"error" */, DateTimeOffset? FetchedAt, string? Error, IReadOnlyList<EntryDto> Entries);
  ```
  `FetchedAt` và `Entries` lấy từ snapshot **Ok** gần nhất (nếu có); `Error` từ snapshot Error mới hơn.

- [ ] **Step 1: Test thất bại** (factory thay `ILeaderboardSource` bằng nguồn giả, `SchedulerEnabled=false`, DB in-memory dùng chung connection): `List_returns_empty_state_before_any_snapshot`; `List_returns_ok_card_with_max_10_entries`; `Error_after_ok_keeps_old_entries_and_state_error`; `Stale_when_older_than_two_intervals` (FakeTimeProvider); `Board_detail_returns_all_entries`; `Unknown_board_returns_404_problem_details`; `Refresh_runs_source_and_returns_cards`; `Refresh_twice_within_minute_returns_429_with_retry_after`; `Refresh_unknown_source_returns_404`; `Refresh_from_non_loopback_returns_403`.
- [ ] **Step 2:** Chạy → FAIL. **Step 3:** Cài đặt endpoints; cooldown giữ trong `ConcurrentDictionary<string, DateTimeOffset>` singleton dùng `TimeProvider`. **Step 4:** `dotnet test` → PASS toàn bộ.
- [ ] **Step 5:** Chạy thật `dotnet run --project src/Api`, `curl -X POST localhost:5080/api/leaderboards/opencode/refresh` và `curl localhost:5080/api/leaderboards`; đọc output xác nhận có dữ liệu thật (cần mạng); lặp với `openrouter`. Dừng tiến trình bạn đã chạy.
- [ ] **Step 6: Checkpoint:** `feat(api): leaderboard endpoints`.

### Task 7: Brief giao diện

**Files:**
- Modify: `PRODUCT.md`
- Create: brief ở `.impeccable/surfaces/` do `/impeccable shape` tạo

- [ ] **Step 1:** Cập nhật `PRODUCT.md`: Users = chủ repo (cá nhân); Product Purpose = trang tổng hợp ranking/leaderboard để xem nhanh, sau này thêm tin tức; giữ mục Brand Commitments.
- [ ] **Step 2:** Chạy `/impeccable shape` cho trang "Leaderboards" (lưới thẻ; mỗi thẻ: nhãn nguồn, tiêu đề board, top 5–10 dòng rank/name/value, thời điểm cập nhật; trạng thái loading/empty/error/stale; mobile + desktop). Đọc `PRODUCT.md` và `DESIGN.md` trước. Người dùng duyệt brief trước khi sang Task 8.
- [ ] **Step 3: Checkpoint:** `docs: product purpose and leaderboards brief`.

### Task 8: Trang tổng quan (web)

**Files:**
- Create: `apps/web/src/features/leaderboards/useLeaderboards.ts`, `BoardCard.tsx`, `LeaderboardsPage.tsx`, `format.ts`
- Modify: `apps/web/src/App.tsx` (thay nội dung health bằng `LeaderboardsPage`, giữ `usePing` ở thanh trạng thái nếu brief yêu cầu), `apps/web/src/index.css` (chỉ thêm class dùng token có sẵn)
- Test: `apps/web/src/features/leaderboards/LeaderboardsPage.test.tsx`, `format.test.ts`; cập nhật `App.test.tsx`

**Interfaces:**
- Consumes: API Task 6.
- Produces:
  ```ts
  export interface Entry { rank: number; name: string; value: number | null; unit: string; extra: Record<string,string> }
  export interface Board { key: string; sourceId: string; sourceName: string; title: string; state: 'empty'|'ok'|'stale'|'error'; fetchedAt: string|null; error: string|null; entries: Entry[] }
  export const useLeaderboards: () => UseQueryResult<Board[]>        // queryKey ['leaderboards']
  export function formatValue(value: number | null, unit: string): string   // 84.6e12,'tokens' → '84.6T'; null → '—'
  ```

- [ ] **Step 1: Test thất bại** (mock `fetch` bằng `vi.stubGlobal`, `QueryClient` `retry:false`): `format.test.ts` — `84.6e12`→`84.6T`, `1500`→`1.5K`, `null`→`—`; `LeaderboardsPage.test.tsx` — hiện trạng thái loading (role `status`); hiện thẻ có heading là title board và các dòng theo thứ tự rank; thẻ `empty` hiện chữ "Chưa có dữ liệu"; thẻ `error` có `role="alert"` kèm thông báo và vẫn liệt kê entry cũ nếu có; thẻ `stale` hiện nhãn "Dữ liệu cũ" cùng thời điểm cập nhật; `value: null` hiện "—"; lỗi cả request hiện `role="alert"`.
- [ ] **Step 2:** `npm test` trong `apps/web` → FAIL.
- [ ] **Step 3:** Cài đặt theo brief Task 7; dùng `.panel`, `.tb-cell`, token sẵn có; cam "net" chỉ cho error/stale; thời gian hiển thị tương đối kèm giá trị tuyệt đối trong `title`/`<time dateTime>`.
- [ ] **Step 4:** `npm run lint`, `npm test`, `npm run build` đều xanh (đọc output). `npx impeccable detect apps/web/src` không có phát hiện mới.
- [ ] **Step 5:** Chạy API + `npm run dev`, bấm refresh các nguồn bằng curl, chụp screenshot mobile (~390px) và desktop (~1440px), kiểm tra thẻ ok/empty/error bằng mắt; chạy `/impeccable critique`.
- [ ] **Step 6:** Chạy `/impeccable document` nếu token thị giác thay đổi; cập nhật `AGENTS.md` (Map/Commands/Gotchas: thư mục `data/`, endpoint refresh, nguồn arena.ai còn hoãn).
- [ ] **Step 7: Checkpoint:** `feat(web): leaderboards dashboard`.

## Ngoài phạm vi bản này
Artificial Analysis, Star History (GitHub API), arena.ai, tin tức, biểu đồ lịch sử, tính đổi hạng — mỗi cái một vòng riêng bắt đầu từ brainstorming ngắn.
