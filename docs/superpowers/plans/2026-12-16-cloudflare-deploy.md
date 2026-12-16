# Deploy API + web lên Cloudflare Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Chạy `apps/api` (FastAPI) và `apps/web` (SPA) trên một Cloudflare Worker, lưu snapshot ở D1, lấy dữ liệu bằng Cron mỗi 12 giờ, deploy bằng GitHub Actions.

**Architecture:** Port FastAPI chạy local đã có ở `apps/api` (không phải `apps/api-py` như spec nói; .NET đã bị xoá). Tách lớp lưu trữ thành interface async với hai cài đặt (SQLite cho test/dev, D1 cho Worker), thay khoá/cooldown trong bộ nhớ bằng lease/cooldown trong store, thay loopback bằng bearer `LEADERBOARD_REFRESH_TOKEN`. Task 1 deploy thử bỏ đi **trước** để đo kết nối từng nguồn và CPU (cổng 1 đã chốt).

**Tech Stack:** Python ≥3.12, FastAPI, Cloudflare Python Workers (`workers-py`/`pywrangler`), D1, Cron Triggers, Workers static assets, GitHub Actions + `cloudflare/wrangler-action`, Node ≥22.19 cho `pywrangler`.

**Spec:** `docs/superpowers/specs/2026-12-16-fastapi-cloudflare-migration-design.md`

## Global Constraints

- Hợp đồng JSON `/api/leaderboards` không đổi: `apps/api/app/leaderboards/schemas.py`, `apps/web/src/features/leaderboards/useLeaderboards.ts`, test `test_card_json_shape_matches_web_contract`. Không sửa `apps/web/src`.
- Cron: `0 */12 * * *`. Chu kỳ mọi nguồn trên Worker = 720 phút qua wrangler `vars` `LEADERBOARD_INTERVAL_MINUTES_<NGUỒN>` (khoá: `opencode`, `openrouter`, `openrouterapps`, `skillssh`, `arena`, `github`, `artificialanalysis`). Stale = 2× chu kỳ.
- Spec nói 5 nguồn, code có 6 nguồn luôn bật (+ Artificial Analysis nếu có key): smoke và đo phải phủ tất cả.
- `fetched_at` là epoch mili giây UTC (int). Snapshot không ghi đè; lỗi vẫn là snapshot; giữ 30 ngày trừ snapshot ok mới nhất mỗi board.
- Mọi request HTTP đi ra có timeout. Lỗi một nguồn thành snapshot lỗi, không làm các nguồn khác ngừng.
- Secret (`CLOUDFLARE_API_TOKEN`, `CLOUDFLARE_ACCOUNT_ID`, `LEADERBOARD_REFRESH_TOKEN`, `LEADERBOARD_GITHUB_TOKEN`) chỉ ở GitHub Secrets / Worker secret, không commit. Action trong workflow ghim theo SHA (có `zizmor.yml`), lấy SHA bằng `gh api repos/<owner>/<repo>/git/ref/tags/<tag>`.
- Chỉ deploy khi được phép: Task 1 được phép (cổng 1, chạy `workflow_dispatch`). Deploy tự động khi push `main` (Task 6) chỉ bật sau khi người dùng đồng ý merge vào `main`; không tự push/merge `main`.
- Giới hạn Cloudflare (CPU, số truy vấn D1, tham số bind, cron, gói thư viện Pyodide) phải đối chiếu docs chính thức ở Task 1; ghi nguồn và số vào report. Vượt giới hạn CPU gói Paid → dừng, quay lại thiết kế phương án B (cổng 2).
- Verify mỗi task: trong `apps/api` chạy `uv run ruff check`, `uv run ruff format --check`, `uv run pytest -q`; trong `apps/web` chỉ `npm run build` khi task đụng web/dist.

## Review Focus

1. Cột NULL từ D1 (`value`, `error`) phải ra `None`, không phải dict rỗng. Test ở Task 3.
2. Hai lần chạy chồng nhau cho cùng một nguồn (cron + refresh tay) chỉ chạy một. Test ở Task 2.
3. Lease treo do Worker chết giữa chừng phải tự hết hạn và chạy lại được. Test ở Task 2.
4. Refresh: `Authorization` thiếu/rỗng/`Bearer ` rỗng, hoặc chưa cấu hình secret, tuyệt đối không được qua. Test ở Task 4.
5. Board nhiều dòng (500 entry) không vượt giới hạn số tham số/lệnh của D1. Test ở Task 3.
6. Cron 12h: lần chạy sau có `elapsed` ngắn hơn `interval` vài giây (giờ ghi muộn hơn giờ cron) vẫn phải chạy, không bỏ lỡ cả chu kỳ. Test ở Task 5.
7. `/api/<không có>` phải trả ProblemDetails 404 JSON, không rơi vào fallback SPA `index.html`. Kiểm ở Task 6.

---

### Task 1: Deploy thử bỏ đi và đo (cổng 1)

**Files:**
- Create: `apps/api/wrangler.jsonc`, `apps/api/src/entry.py`, `.github/workflows/deploy-smoke.yml`, `.vaults/reports/cloudflare-smoke-2026-12-16.md`
- Modify: `apps/api/pyproject.toml` (`requires-python = ">=3.12"`, dev deps `workers-py`, `workers-runtime-sdk`; `target-version = "py312"`), `apps/api/.python-version` → `3.12`, `apps/api/uv.lock`

**Interfaces:**
- Produces: Worker `daily-new-smoke` với `GET /probe` trả `[{"source": str, "ok": bool, "error": str | None, "wall_ms": int, "boards": int}]` cho mọi nguồn trong `build_sources`; `GET /api/ping` qua FastAPI. Report ghi: `httpx` và `beautifulsoup4` chạy được trên Workers hay không, nguồn nào bị chặn từ IP Worker, CPU time (GraphQL analytics hoặc dashboard) của `/probe`, giới hạn đã đối chiếu docs.

- [ ] **Step 1: Đối chiếu docs Cloudflare** (Python Workers, D1 limits, Workers limits/pricing, cron triggers, static assets). Ghi từng giới hạn + URL vào report. Xác nhận tên cấu hình `wrangler.jsonc` (`compatibility_flags`, `assets`, `triggers.crons`, `d1_databases`).
- [ ] **Step 2: Viết `src/entry.py`** (`class Default(WorkerEntrypoint)` với `fetch`; `/probe` chạy từng `source.fetch()` bọc try/except, đo `time.perf_counter`; mọi thứ khác chuyển FastAPI `app.main.app` qua ASGI bridge của `workers`). Không tạo D1 ở task này.
- [ ] **Step 3: `deploy-smoke.yml`** chỉ `workflow_dispatch`, Node 22 (≥22.19), `uv sync`, `uv run pywrangler deploy` trong `apps/api` với `CLOUDFLARE_API_TOKEN`/`CLOUDFLARE_ACCOUNT_ID` từ secrets. Chạy `zizmor` cục bộ nếu có.
- [ ] **Step 4: Chạy `pywrangler dev` cục bộ** (Node ≥22.19), `curl localhost:<cổng>/api/ping` ra 200. Nếu import `httpx`/`bs4` lỗi trên Pyodide, ghi lại; Task 2 thêm bước adapter (bước 6 của Task 2).
- [ ] **Step 5: Kích hoạt** `gh workflow run deploy-smoke.yml`, chờ xong, gọi `https://<worker>.workers.dev/probe` vài lần, lưu kết quả vào report (bảng nguồn × ok/lỗi/wall_ms) kèm CPU time thực.
- [ ] **Step 6: Quyết định** ghi cuối report: (a) mọi nguồn lấy được / nguồn nào bị chặn (cho phép để lỗi theo cổng 3); (b) CPU nằm trong giới hạn Paid hay không — nếu không, **dừng plan này** và báo người dùng (cổng 2: sang Hono/TypeScript); (c) cần adapter HTTP hay không.
- [ ] **Step 7: Verify + Commit**

Run: `cd apps/api && uv run ruff check && uv run ruff format --check && uv run pytest -q` — Expected: xanh.

```bash
git add apps/api .github/workflows/deploy-smoke.yml .vaults/reports/cloudflare-smoke-2026-12-16.md
git commit -m "chore(api): deploy thử Python Worker để đo nguồn và CPU"
```

### Task 2: Store async + lease/cooldown trong store

**Files:**
- Create: `apps/api/migrations/0001_init.sql`, `apps/api/app/leaderboards/store_protocol.py`, `apps/api/tests/test_store_contract.py`
- Modify: `apps/api/app/leaderboards/store.py` (đổi tên lớp thành `SqliteSnapshotStore`, method async, nạp schema từ `migrations/0001_init.sql`), `runner.py`, `scheduler.py`, `cooldown.py`, `services.py`, `endpoints.py`, `main.py`, `tests/*` đang dùng store (`test_core.py`, `test_services.py`, `test_endpoints.py`)
- Test: `apps/api/tests/test_store_contract.py`

**Interfaces:**
- Produces (`store_protocol.py`): `class SnapshotStore(Protocol)` với async: `save_ok(source_id: str, board_key: str, at: datetime, entries: list[BoardEntry]) -> None`, `save_error(source_id, board_key, at, error: str) -> None`, `latest(board_key: str, status: SnapshotStatus) -> StoredSnapshot | None`, `last_fetch(source_id: str) -> datetime | None`, `prune(older_than: datetime) -> int`, `try_lease(source_id: str, now: datetime, ttl: timedelta) -> bool`, `release_lease(source_id: str) -> None`, `try_cooldown(source_id: str, now: datetime, window: timedelta) -> timedelta | None` (None nếu được phép và ghi nhận; ngược lại thời gian còn chờ).
- `migrations/0001_init.sql`: bảng `snapshots`, `entries`, các index hiện có, thêm `leases(source_id TEXT PRIMARY KEY, locked_until INTEGER NOT NULL)` và `cooldowns(source_id TEXT PRIMARY KEY, last_at INTEGER NOT NULL)`.
- `IngestionRunner.run` dùng `try_lease` (TTL 5 phút) thay `asyncio.Lock`; `RefreshCooldown` gọi `store.try_cooldown(..., WINDOW)`.

- [ ] **Step 1: Viết `test_store_contract.py`** (fixture tham số hoá `store` — hiện chỉ SQLite `:memory:`, Task 3 thêm D1). Test: `test_save_ok_then_latest_roundtrip`, `test_error_snapshot_does_not_replace_ok`, `test_prune_keeps_latest_ok_per_board`, `test_lease_blocks_second_holder`, `test_expired_lease_can_be_retaken` (lease TTL qua, `now` tiến), `test_release_lease_allows_retake`, `test_cooldown_returns_remaining_then_none_after_window`, `test_null_value_and_error_roundtrip_as_none`.
- [ ] **Step 2: Chạy** `uv run pytest tests/test_store_contract.py -q` — Expected: FAIL (chưa có async/lease).
- [ ] **Step 3: Triển khai** protocol + `SqliteSnapshotStore` async (vẫn `sqlite3` đồng bộ bên trong, `async def` bọc), migration file, các method `try_lease`/`release_lease`/`try_cooldown`.
- [ ] **Step 4: Cập nhật** runner (lease; một nguồn đang giữ lease thì bỏ qua, giữ log), cooldown, scheduler, services, endpoints, main và các test cũ cho API async; thêm `test_core.py::test_overlapping_runs_execute_once` (hai `run` đồng thời, `fetch` chặn bằng gate, `calls == 1`).
- [ ] **Step 5: Chạy toàn bộ** `uv run pytest -q` — Expected: PASS, `filterwarnings=error` không phát sinh cảnh báo.
- [ ] **Step 6 (chỉ nếu report Task 1 nói cần): adapter HTTP.** Thêm `app/http_client.py` với lớp cùng bề mặt mà nguồn dùng (`get(url, headers=None)`, kết quả có `status_code`, `text`, `is_success`, `raise_for_status()`, timeout 30s) bọc `fetch` của Workers; `make_http_client` trả adapter khi chạy trên Workers. Test: nguồn hiện có chạy được với adapter giả.
- [ ] **Step 7: Commit** `refactor(api): store async, lease và cooldown trong store`.

### Task 3: D1 store

**Files:**
- Create: `apps/api/app/leaderboards/d1_store.py`, `apps/api/tests/fake_d1.py`
- Modify: `apps/api/tests/test_store_contract.py` (thêm tham số fixture `d1`)

**Interfaces:**
- Consumes: `SnapshotStore` (Task 2), `migrations/0001_init.sql`.
- Produces: `class D1SnapshotStore(db: Any)` cài `SnapshotStore`; `db` là binding D1 (`db.prepare(sql).bind(*args)` rồi `.run()`, `.first()`, `.all()`; `db.batch([stmts])`). `FakeD1(sqlite_path=":memory:")` trong `fake_d1.py` mô phỏng đúng bề mặt đó bằng `sqlite3`, trả `results` là list và NULL → `None`.

- [ ] **Step 1: Mở rộng contract test** chạy cả `SqliteSnapshotStore` và `D1SnapshotStore(FakeD1())`; thêm `test_save_ok_500_entries` (500 entry, `latest(...).entries` đủ 500, không dòng nào mất) và xác nhận test NULL của Task 2 vẫn chạy cho D1.
- [ ] **Step 2: Chạy** — Expected: FAIL cho tham số `d1` (chưa có lớp).
- [ ] **Step 3: Triển khai `D1SnapshotStore`**: `save_ok` ghi snapshot trước, lấy `id` từ `last_row_id`/`meta`, rồi chèn entries bằng `db.batch` chia lô (mỗi lệnh một dòng 6 tham số; kích thước lô theo giới hạn đã ghi ở report Task 1). `try_lease` dùng một `INSERT ... ON CONFLICT DO UPDATE ... WHERE locked_until <= ?` và đọc `changes` để biết có giành được không (cùng cách cho `try_cooldown`). Thời gian là epoch ms.
- [ ] **Step 4: Chạy** `uv run pytest -q` — Expected: PASS cả hai store.
- [ ] **Step 5: Commit** `feat(api): D1SnapshotStore và FakeD1 cho test`.

### Task 4: Cấu hình Worker và refresh có bearer

**Files:**
- Modify: `apps/api/app/config.py` (thêm `refresh_token: str | None` từ `LEADERBOARD_REFRESH_TOKEN`), `apps/api/app/leaderboards/endpoints.py`, `apps/api/tests/test_endpoints.py`, `apps/api/tests/test_config.py`, `apps/api/AGENTS.md` (mục refresh)

**Interfaces:**
- Consumes: `Settings.from_env(env: dict[str, str])` (đã nhận dict; Worker truyền dict dựng từ `env` binding).
- Produces: refresh yêu cầu `Authorization: Bearer <token>` so khớp bằng `secrets.compare_digest`; bỏ `_is_loopback` và kiểm Origin. Thứ tự lỗi: 403 (không cấu hình secret hoặc sai/thiếu token) → 404 (nguồn lạ) → 429 (kèm `Retry-After`) → 200.

- [ ] **Step 1: Viết test** `test_refresh_403_when_no_secret_configured`, `test_refresh_403_without_header`, `test_refresh_403_wrong_token`, `test_refresh_403_empty_bearer` (`Authorization: Bearer ` khi secret rỗng/đặt), `test_refresh_404_unknown_source_with_valid_token`, `test_refresh_429_has_retry_after`, `test_refresh_200_with_valid_token`; đổi `test_refresh_rejects_non_loopback_client` thành các test trên; thêm test config đọc `LEADERBOARD_REFRESH_TOKEN`.
- [ ] **Step 2: Chạy** — Expected: FAIL.
- [ ] **Step 3: Triển khai** theo Interfaces; ProblemDetails giữ nguyên định dạng.
- [ ] **Step 4: Chạy** `uv run pytest -q` — Expected: PASS.
- [ ] **Step 5: Commit** `feat(api): refresh dùng bearer token thay loopback`.

### Task 5: Worker entry, scheduled tick, Cron 12h

**Files:**
- Create: `apps/api/src/entry.py` (thay bản smoke), `apps/api/app/leaderboards/tick.py`, `apps/api/tests/test_tick.py`
- Modify: `apps/api/wrangler.jsonc` (Worker `daily-new`, binding D1 `DB`, `triggers.crons: ["0 */12 * * *"]`, `vars` intervals = 720, `LEADERBOARD_SCHEDULER_ENABLED=false`), `apps/api/app/leaderboards/scheduler.py` (dùng chung `run_due`)

**Interfaces:**
- Consumes: `SnapshotStore`, `IngestionRunner`, `D1SnapshotStore`.
- Produces: `async def run_due(sources: Sequence[LeaderboardSource], runner: IngestionRunner, store: SnapshotStore, now: datetime) -> list[str]` trả id nguồn đã chạy; một nguồn đến hạn khi chưa từng lấy hoặc `now - last >= interval - DUE_SLACK` (`DUE_SLACK = timedelta(minutes=5)`); sau đó `store.prune(now - RETENTION)`. `entry.py`: `scheduled(controller, env, ctx)` dựng `Leaderboards` từ `env`, gọi `run_due`; `fetch` chuyển FastAPI (app dựng một lần mỗi isolate với `store=D1SnapshotStore(env.DB)`, `sources` thật, `scheduler_enabled=False`).

- [ ] **Step 1: Viết `test_tick.py`**: `test_first_tick_runs_all_sources`, `test_second_tick_within_interval_runs_none`, `test_tick_just_short_of_interval_still_runs` (elapsed = interval − 10 giây, vì giờ ghi muộn hơn cron), `test_one_failing_source_does_not_stop_others`, `test_tick_prunes_old_snapshots`. Dùng `FakeSource`, `FakeD1`, `Clock`.
- [ ] **Step 2: Chạy** — Expected: FAIL.
- [ ] **Step 3: Triển khai `run_due`**, cho `LeaderboardScheduler.tick` gọi lại nó (giữ hành vi dev cục bộ: vòng 60 giây).
- [ ] **Step 4: Viết `entry.py`** mỏng (không logic nghiệp vụ), cấu hình `wrangler.jsonc` theo Global Constraints.
- [ ] **Step 5: Tạo D1 và áp migration** (`wrangler d1 create daily-new`, ghi `database_id` vào `wrangler.jsonc`, `wrangler d1 migrations apply DB --local` rồi `pywrangler dev` + `curl /api/leaderboards` ra 200 với thẻ `empty`). Migration `--remote` do workflow ở Task 6 áp.
- [ ] **Step 6: Chạy** `uv run pytest -q` + ruff — Expected: xanh.
- [ ] **Step 7: Commit** `feat(api): Worker entry, tick theo cron 12h, D1`.

### Task 6: Web tĩnh cùng Worker và deploy workflow

**Files:**
- Modify: `apps/api/wrangler.jsonc` (`assets.directory = "../web/dist"`, `not_found_handling = "single-page-application"`, `run_worker_first = ["/api/*"]`), `.github/workflows/ci.yml` (job api dùng Python 3.12 qua `.python-version`)
- Create: `.github/workflows/deploy.yml`

**Interfaces:**
- Produces: workflow `deploy` chạy khi push `main` (và `workflow_dispatch`), `needs` hai job CI tương đương (`ruff`, `pytest`, `npm ci && npm run lint && npm test && npm run build`), rồi `wrangler d1 migrations apply DB --remote`, rồi deploy bằng `cloudflare/wrangler-action` (ghim SHA), Node ≥22.19, `permissions` tối thiểu, secrets `CLOUDFLARE_API_TOKEN`/`CLOUDFLARE_ACCOUNT_ID`.

- [ ] **Step 1: Cấu hình assets**, `cd apps/web && npm run build`, `pywrangler dev` cục bộ: `GET /` ra `index.html`, `GET /leaderboards` (đường dẫn SPA) ra `index.html`, `GET /api/khong-co` ra **404 `application/problem+json`** (không phải HTML).
- [ ] **Step 2: Viết `deploy.yml`**, chạy `zizmor` cục bộ hoặc đẩy nhánh để `zizmor.yml` xác nhận.
- [ ] **Step 3: Hướng dẫn một lần cho chủ repo** (ghi vào `apps/api/AGENTS.md`): `wrangler secret put LEADERBOARD_REFRESH_TOKEN` (và `LEADERBOARD_GITHUB_TOKEN`, `LEADERBOARD_ARTIFICIAL_ANALYSIS_API_KEY` nếu dùng). Agent không tự đặt secret.
- [ ] **Step 4: Xin phép người dùng** trước khi merge vào `main` (merge kích hoạt deploy thật). Sau khi được phép: merge, theo dõi run `deploy`, mở URL `workers.dev`.
- [ ] **Step 5: Commit** `ci: deploy Cloudflare khi push main`.

### Task 7: Đo CPU đầy đủ, tài liệu, dọn

**Files:**
- Create: `.vaults/reports/cloudflare-cpu-measurement-2026-12-16.md`
- Modify: `AGENTS.md` (gỡ Gotcha "Spec migration sang Cloudflare…", thêm lệnh deploy/dev Worker và Node ≥22.19), `apps/api/AGENTS.md` (Worker, D1, cron 12h, refresh bearer, lệnh `pywrangler dev`), `Makefile` (thêm `dev-worker`), `docs/superpowers/specs/2026-12-16-leaderboard-hub-design.md` (đánh dấu bị thay thế một phần), spec migration (Trạng thái: đã deploy)

- [ ] **Step 1: Kích mỗi nguồn một lần** bằng `curl -X POST -H "Authorization: Bearer $TOKEN" https://<worker>/api/leaderboards/<sourceId>/refresh` (cách nhau ≥1 phút cho cùng nguồn), xác nhận `/api/leaderboards` có thẻ `ok` hoặc `error` đúng nguyên nhân cho từng nguồn.
- [ ] **Step 2: Đo CPU time thực** của một lần `scheduled` đủ nguồn (đợi cron hoặc dùng cách kích cron của wrangler; đọc từ analytics) và ghi vào report cùng giới hạn gói Paid. Vượt giới hạn → dừng và báo người dùng.
- [ ] **Step 3: Cập nhật tài liệu** như danh sách Files; lệnh nào ghi vào `AGENTS.md` phải đã chạy thử.
- [ ] **Step 4: Verify toàn repo**: `make verify` — Expected: xanh. Dẫn output.
- [ ] **Step 5: Commit** `docs: cập nhật AGENTS và spec sau khi deploy Cloudflare`.
