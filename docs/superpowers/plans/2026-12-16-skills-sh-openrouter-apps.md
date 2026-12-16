# skills.sh + OpenRouter Apps Sources Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Hai nguồn leaderboard mới: skills.sh (skill theo lượt cài) và OpenRouter Apps (app theo token).

**Architecture:** Mỗi nguồn là một file parser trong `apps/api/app/sources/` cài `LeaderboardSource`, mô phỏng `openrouter.py`: parse HTML bằng BeautifulSoup, kiểm tra cấu trúc, lệch thì `SourceParseError`. Đăng ký ở `build_sources`; web chỉ thêm ghi nguồn (đơn vị `installs`/`tokens` đã được `formatValue` xử lý, không cần sửa `format.ts`).

**Tech Stack:** Python 3.11, FastAPI, httpx, BeautifulSoup, pytest (`filterwarnings=error`); React/Vitest.

**Spec:** `docs/superpowers/specs/2026-12-16-skills-sh-openrouter-apps-design.md`

## Global Constraints

- Source id `skillssh` (tên hiển thị "skills.sh") và `openrouterapps` (tên hiển thị "OpenRouter Apps"); board key dạng `sourceId/boardId`.
- Board: `skillssh/all-time`, `skillssh/trending`, `skillssh/hot`; `openrouterapps/top-today`, `openrouterapps/top-coding-agents`.
- `BoardEntry(rank, name, value, unit, extra)`; unit `installs` (skills.sh) và `tokens` (OpenRouter Apps).
- Chu kỳ mặc định `timedelta(hours=3)`; tham số `interval: timedelta | None`; env `LEADERBOARD_INTERVAL_MINUTES_SKILLSSH` / `_OPENROUTERAPPS`.
- skills.sh chuyển hướng 308 sang `www.skills.sh`: gọi thẳng URL `https://www.skills.sh/...`.
- Parser không gọi mạng; test dùng fixture ở `apps/api/tests/fixtures` (đã chụp sẵn: `skillssh-all-time.html`, `skillssh-trending.html`, `skillssh-hot.html`, `openrouter-apps.html`). Không đổi hình JSON `/api/leaderboards`.
- Thà báo lỗi còn hơn đoán số. Lệnh verify: `cd apps/api && uv run ruff check && uv run pytest`; `cd apps/web && npm run lint && npm test && npm run build`.

## Review Focus

- Tab `hot` có ít lượt cài hơn nên ngưỡng số dòng tối thiểu của nó phải thấp hơn hai tab kia.
- Tên skill trùng ở hai repo (`agent-browser`): giữ cả hai, không dedupe theo tên.
- Nguồn kiểu domain (`/site/<domain>/<skill>`) không có `owner/repo`: `extra.source` lấy từ chữ trong `<p>`, không từ `href`.
- Số rút gọn `4.8M`, `994.1K`, `27` đều đọc ra số bằng `parse_token_count`; không đọc được → `value=None` + `extra.raw`; cả bảng không đọc được → lỗi.
- Trang challenge/HTML rỗng → `SourceParseError`, không phải bảng rỗng.

---

### Task 1: skills.sh source

**Files:**
- Create: `apps/api/app/sources/skills_sh.py`
- Test: `apps/api/tests/test_skills_sh.py`

**Interfaces:**
- Produces: `parse(html: str, board_key: str, *, min_rows: int) -> BoardResult`; `class SkillsShSource` với `id = "skillssh"`, `display_name = "skills.sh"`, `interval`, `boards` (3 `BoardInfo`), `async fetch() -> list[BoardResult]` (GET `https://www.skills.sh/`, `/trending`, `/hot` tuần tự); `__init__(self, http: httpx.AsyncClient, interval: timedelta | None = None)`.

Cấu trúc HTML (đã kiểm tra trên fixture): mỗi skill là `<a href="/owner/repo/skill">` chứa `<span>` hạng, `<h3>` tên, `<p>` nguồn, và span `font-mono text-sm text-foreground` cuối là lượt cài (`4.8M`). Tab `hot` có hai span như vậy: lượt cài 1 giờ rồi `change` (`+27`). Dòng gộp "+N more from" là `div role=button` không có `<h3>`: bỏ qua; hạng vì thế cách quãng (ví dụ trending: 1 rồi 5).

- [ ] **Step 1: Write failing tests** trong `test_skills_sh.py` (dùng `fx`, `client_for` từ `conftest`):
  - `test_all_time_first_rows`: hạng 1 = `find-skills`, `extra["source"] == "vercel-labs/skills"`, `unit == "installs"`, `value == pytest.approx(4.8e6)`; hạng 2 = `agent-browser`.
  - `test_ranks_strictly_increase`: hạng tăng chặt dần, `len(entries) >= 100`.
  - `test_trending_first_row`: hạng 1 `ai-video-generation`, source `beltsh/superpowers`, `value == pytest.approx(25.9e3)`; có một dòng hạng 5 tên `agent-browser`.
  - `test_hot_has_change`: hạng 1 `pptx-nova`, `value == 27`, `extra["change"] == "+27"`.
  - `test_throws_on_challenge_page` (`"<html>Just a moment...</html>"`) và `test_throws_when_too_few_rows` (chỉ giữ 3 dòng đầu của fixture) → `SourceParseError`.
  - `test_throws_when_no_value_readable`: thay chữ số lượt cài bằng `many` → `SourceParseError`.
  - `test_fetch_requests_three_tabs`: handler ghi URL, mong `["https://www.skills.sh/", "https://www.skills.sh/trending", "https://www.skills.sh/hot"]` và board key `skillssh/all-time`, `skillssh/trending`, `skillssh/hot`.
- [ ] **Step 2: Run** `cd apps/api && uv run pytest tests/test_skills_sh.py -v` → FAIL (module chưa có).
- [ ] **Step 3: Implement** `skills_sh.py`: chọn `a` có `h3` con; hạng là số nguyên ASCII ở span đầu (không đọc được → lỗi); nguồn từ `<p>`; lượt cài là span `font-mono` cuối (ở `hot`: lượt cài là span kế cuối, `change` là span cuối); `min_rows` = 50 cho `all-time`/`trending`, 10 cho `hot`; lỗi nếu mọi `value` là None.
- [ ] **Step 4: Run** lại test → PASS; `uv run ruff check` sạch.
- [ ] **Step 5: Commit** `feat(api): add skills.sh source` (kèm 3 fixture skills.sh).

### Task 2: OpenRouter Apps source

**Files:**
- Create: `apps/api/app/sources/openrouter_apps.py`
- Test: `apps/api/tests/test_openrouter_apps.py`

**Interfaces:**
- Produces: `parse(html: str) -> list[BoardResult]` (2 board, đúng thứ tự: today rồi coding agents); `class OpenRouterAppsSource` với `id = "openrouterapps"`, `display_name = "OpenRouter Apps"`, `interval`, `boards`, `fetch()` (GET `https://openrouter.ai/apps`); `__init__(self, http: httpx.AsyncClient, interval: timedelta | None = None)`.

Cấu trúc HTML (đã kiểm tra): `section#global-ranking` có 20 `a[href^="/apps/"]`, mỗi cái có span hạng dạng `1.`, tên ở `span.font-medium`, chip danh mục, tokens là chữ `2.8T` ở cuối dòng. Bảng "Top Coding Agents": `table` dưới `h2`/`h3` đó, `th[scope=col]` = `App`, `Tokens`, 5 dòng, không có cột hạng (hạng = thứ tự dòng).

- [ ] **Step 1: Write failing tests**:
  - `test_top_today_rows`: key `openrouterapps/top-today`, 20 dòng, hạng 1..20, hạng 1 `Claude Code` `value == pytest.approx(2.8e12)` `unit == "tokens"`, hạng 2 `Hermes Agent`.
  - `test_top_coding_agents_rows`: key `openrouterapps/top-coding-agents`, 5 dòng, hạng 1..5, dòng đầu `Claude Code`.
  - `test_throws_when_headers_change` (đổi `>Tokens<` → `>Cost<`), `test_throws_when_global_ranking_missing`, `test_throws_when_fewer_rows` (xoá dòng: today `< 10`, coding `< 3`), `test_throws_on_challenge_page`.
  - `test_fetch_requests_apps_page`: URL đúng `https://openrouter.ai/apps`, trả 2 board.
- [ ] **Step 2: Run** `uv run pytest tests/test_openrouter_apps.py -v` → FAIL.
- [ ] **Step 3: Implement** theo `openrouter.py` (kiểm tra tiêu đề cột, số dòng, `parse_token_count`, `extra["raw"]` khi không đọc được, lỗi nếu cả bảng không đọc được); `extra["category"]` ở `top-today` nếu có chip danh mục.
- [ ] **Step 4: Run** test + `uv run ruff check` → PASS/sạch.
- [ ] **Step 5: Commit** `feat(api): add OpenRouter Apps source` (kèm fixture).

### Task 3: Đăng ký nguồn, ghi nguồn ở web, kiểm tra thật

**Files:**
- Modify: `apps/api/app/leaderboards/services.py` (`build_sources`, thêm hai nguồn sau `ArenaSource`)
- Test: test hiện có của `build_sources`/config (`apps/api/tests/test_config.py`; nếu không hợp thì `tests/test_core.py`)
- Modify: `apps/web/src/features/leaderboards/SourceCredits.tsx` (thêm hai mục `CREDITS`), test `SourceCredits.test.tsx`
- Modify: `apps/api/AGENTS.md` (dòng "Nguồn hiện có")

**Interfaces:**
- Consumes: `SkillsShSource(http, interval)`, `OpenRouterAppsSource(http, interval)`; `settings.intervals.get("skillssh")` / `.get("openrouterapps")`.

- [ ] **Step 1: Write failing tests**: `test_build_sources_includes_skillssh_and_openrouterapps` (id có mặt; với `intervals={"skillssh": timedelta(minutes=30)}` thì `interval == timedelta(minutes=30)`); web: ca mới trong `SourceCredits.test.tsx` để thẻ `skillssh` và `openrouterapps` hiện liên kết tới `https://www.skills.sh/` và `https://openrouter.ai/apps`.
- [ ] **Step 2: Run** `uv run pytest -k build_sources -v` và `cd apps/web && npm test -- SourceCredits` → FAIL.
- [ ] **Step 3: Implement** như mục Files trên.
- [ ] **Step 4: Verify** `make verify` → mọi lệnh xanh, đọc output. Rồi `make dev`, `curl -X POST localhost:5080/api/leaderboards/skillssh/refresh` và `.../openrouterapps/refresh` (mong 200), mở `localhost:5173` xem hai nhóm thẻ có số liệu thật, chụp màn hình mobile + desktop, chạy `npx impeccable detect apps/web/src`.
- [ ] **Step 5: Commit** `feat: register skills.sh and OpenRouter Apps sources`.
