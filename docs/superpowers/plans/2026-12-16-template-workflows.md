# Template workflows Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Đưa đủ 15 workflow của `fastapi/full-stack-fastapi-template` vào `daily-new`, mỗi file chạy được hoặc cố ý ngủ và có ghi rõ.

**Architecture:** Mỗi nhóm workflow là một task, một PR, mở từ nhánh riêng cắt từ `main`. Công cụ nền (pre-commit, Playwright, Docker, script release) được thêm cùng task cần chúng. Mọi workflow giữ chuẩn hiện có: ghim SHA, `permissions: {}`, `persist-credentials: false`, `timeout-minutes`.

**Tech Stack:** GitHub Actions, `uv`, `pytest`, `npm`/Vite, Playwright, Docker Compose, `prek`, zizmor, `wrangler-action`.

**Spec:** `docs/superpowers/specs/2026-12-16-template-workflows-design.md`. Template để đối chiếu: `gh api repos/fastapi/full-stack-fastapi-template/contents/.github/workflows/<tên>.yml -q .content | base64 -d`.

## Global Constraints

- Nhánh mặc định `main` (template dùng `master`); đường dẫn `apps/api`, `apps/web` (template: `backend`, `frontend`); công cụ `uv`, `npm` (template: `bun`).
- Giữ SQLite; không thêm Postgres, Alembic, Bun, mailpit, adminer.
- Mọi `uses:` ghim SHA đầy đủ kèm comment phiên bản; lấy SHA bằng `gh api repos/<owner>/<repo>/commits/<tag> -q .sha`. SHA đã dùng trong repo: `actions/checkout@3d3c42e5aac5ba805825da76410c181273ba90b1 # v7.0.1`, `astral-sh/setup-uv@36300bab3f61b84e19f32b6bd26b7897f3c7e951 # v10.4.2`, `actions/setup-node@8fccf151e3ba8038c300f83b40c8fd1e94f9c5ce # v7.2.0`.
- `permissions: {}` ở cấp workflow; job cấp quyền tối thiểu; mọi checkout có `persist-credentials: false`; mọi job có `timeout-minutes`.
- Không có bước in toàn bộ `github` context; không `# zizmor: ignore` nếu không có lý do ghi bên cạnh.
- `pull_request_target` chỉ đọc metadata, không checkout hay chạy code của PR.
- Điều kiện `repository_owner` dùng `thanh54833`; repo `thanh54833/daily-new-02`.
- Python ghim ở `apps/api/.python-version`, Node ở `apps/web/.nvmrc`; workflow đọc đúng hai file này.
- `ci.yml` và `make verify` giữ khớp nhau; không sửa `apps/api/pyproject.toml` (nhánh `feat/cloudflare-deploy` đang sửa).
- Hợp đồng JSON API ↔ web không đổi.
- Secret: `PR_TOKEN` (chủ repo tự tạo), `CLOUDFLARE_API_TOKEN`, `CLOUDFLARE_ACCOUNT_ID` (đã có), `PROJECTS_TOKEN` (tuỳ chọn). Biến: `PROJECT_URL` (tuỳ chọn).
- Tài liệu tiếng Việt; identifier, lệnh, path giữ nguyên.

## Review Focus

- Workflow tạo PR chạy khi `PR_TOKEN` chưa đặt: phải báo lỗi rõ ràng, không im lặng thành công.
- `guard-dependencies` gặp PR của chủ repo và của `dependabot[bot]`: phải cho qua; PR của người ngoài: đóng và báo.
- `add-to-project` khi `vars.PROJECT_URL` rỗng: job bỏ qua, không đỏ.
- `prepare_release.py` khi hai file version lệch nhau: phải dừng với thông báo, không ghi một nửa.
- `test-backend` trên PR từ fork: không cần secret nào, vẫn chạy.
- Workflow `workflow_run` (`coverage-status`) khi `test-backend` bị huỷ hoặc thất bại: không báo status sai.

Quy trình kiểm chung cho mọi task có file workflow (gọi là **kiểm workflow**):
1. `uvx zizmor .github/workflows` → `No findings to report`.
2. `python3 -c "import yaml,sys; [yaml.safe_load(open(f)) for f in sys.argv[1:]]" .github/workflows/<file>.yml` → không lỗi.
3. Sau khi push nhánh: `gh run list --branch <nhánh>` → run của workflow mới xanh (zizmor xanh vì `.github/**` đổi). Workflow chỉ chạy từ `main` được ghi "chờ merge" trong report, rồi kiểm lại sau merge.

---

### Task 1: Quản lý PR và issue

**Files:**
- Create: `.github/workflows/detect-conflicts.yml`, `guard-dependencies.yml`, `issue-manager.yml`, `add-to-project.yml`
- Modify: `.github/AGENTS.md` (thêm 4 dòng vào Map, 1 gotcha về `PROJECT_URL`)

**Interfaces:**
- Produces: tên workflow `Conflict detector`, `Guard Dependencies`, `Issue Manager`, `Add to Project`.

- [ ] **Step 1:** Nhánh `feat/wf-pr-issue` từ `main`. Chạy **kiểm workflow** trên bản trống để biết baseline xanh.
- [ ] **Step 2:** Tạo `detect-conflicts.yml` theo template: trigger `push` và `pull_request_target` (`types: [synchronize]`), job quyền `contents: read` + `pull-requests: write`, action `eps1lon/actions-label-merge-conflict` ghim SHA, nhãn `conflicts`. Ghi lý do ngay cạnh trigger vì `pull_request_target` không checkout code PR.
- [ ] **Step 3:** Tạo `guard-dependencies.yml`: `pull_request_target` nhánh `main`, `paths` là `apps/api/pyproject.toml`, `apps/api/uv.lock`, `apps/web/package.json`, `apps/web/package-lock.json`; `actions/github-script` ghim SHA. Cho phép `OWNER`, `MEMBER` và `dependabot[bot]`; ngoài ra comment rồi đóng PR và `core.setFailed`.
- [ ] **Step 4:** Tạo `issue-manager.yml` theo template, `if: github.repository_owner == 'thanh54833'`, action `tiangolo/issue-manager` ghim SHA.
- [ ] **Step 5:** Tạo `add-to-project.yml`: `if: vars.PROJECT_URL != ''`, `actions/add-to-project` ghim SHA, `project-url: ${{ vars.PROJECT_URL }}`, `github-token: ${{ secrets.PROJECTS_TOKEN }}`.
- [ ] **Step 6:** **Kiểm workflow**. Cập nhật Map trong `.github/AGENTS.md`.
- [ ] **Step 7:** Commit `ci: thêm detect-conflicts, guard-dependencies, issue-manager, add-to-project`; push; mở PR vào `main`. Ghi vào report: bốn workflow này chỉ chạy từ `main`, kiểm thật sau merge (tạo PR thử đụng `apps/web/package.json` bằng tài khoản chủ repo để thấy `guard-dependencies` cho qua).

### Task 2: test-backend và coverage-status

**Files:**
- Create: `.github/workflows/test-backend.yml`, `.github/workflows/coverage-status.yml`
- Modify: `.github/AGENTS.md`

**Interfaces:**
- Produces: workflow tên `Test Backend`, job `test-backend`, artifact coverage; `coverage-status` đọc đúng tên workflow và job này.

- [ ] **Step 1:** Đọc `test-backend.yml` và `coverage-status.yml` của template để lấy cách xuất artifact và action `tiangolo/artifact-viewer`.
- [ ] **Step 2:** Tạo `test-backend.yml`: trigger `push` nhánh `main` và `pull_request`; `working-directory: apps/api`; `uv sync --locked`; chạy `uv run --with pytest-cov pytest --cov=app --cov-report=xml`; upload artifact coverage. Không Docker, không sửa `pyproject.toml`.
- [ ] **Step 3:** Tạo `coverage-status.yml`: `workflow_run` của `Test Backend`, `types: [completed]`, chỉ khi `workflow_run.event == 'pull_request'` và `workflow_run.conclusion == 'success'`, repo public; trỏ `workflow: .github/workflows/test-backend.yml`, `coverage_job: test-backend`.
- [ ] **Step 4:** Chạy local để chắc lệnh đúng: `cd apps/api && uv run --with pytest-cov pytest --cov=app -q` → pass, in bảng coverage.
- [ ] **Step 5:** **Kiểm workflow**; commit `ci: thêm test-backend có coverage và coverage-status`; push; PR.

### Task 3: pre-commit

**Files:**
- Create: `.pre-commit-config.yaml`, `.github/workflows/pre-commit.yml`, `.github/workflows/bump-pre-commit-hooks.yml`
- Modify: `AGENTS.md` (một dòng trong Commands về `prek`), `.github/AGENTS.md`

**Interfaces:**
- Consumes: cách chạy lint hiện có (`uv run ruff check`, `uv run ruff format --check` trong `apps/api`; `npm run lint` trong `apps/web`).
- Produces: hook `local-ruff-check`, `local-ruff-format`, `local-web-lint`.

- [ ] **Step 1:** Tạo `.pre-commit-config.yaml` theo mẫu của template: `pre-commit-hooks` (large files, toml, yaml, end-of-file, trailing-whitespace) và `typos`, ghim `rev` theo SHA; ba hook `local` gọi đúng lệnh lint hiện có, có `files:` theo `apps/api/` và `apps/web/`.
- [ ] **Step 2:** Chạy `pre-commit run --all-files` (đã cài ở máy); sửa file bị hook báo lỗi hoặc thêm vào `exclude`. Kỳ vọng: toàn bộ `Passed`. Dòng nào phải loại trừ thì ghi lý do trong cấu hình.
- [ ] **Step 3:** Tạo `pre-commit.yml`: trigger `pull_request`; checkout `persist-credentials: false`; `setup-uv`, `setup-node` đọc `.nvmrc`; cài `prek` bằng `uv tool install` và chạy `prek run --all-files`. Bỏ nhánh "push lại fix lên PR" của template, vì cần `PR_TOKEN` và không phải mục tiêu.
- [ ] **Step 4:** Tạo `bump-pre-commit-hooks.yml`: `schedule` mùng 1 hằng tháng + `workflow_dispatch`, `if: github.repository_owner == 'thanh54833'`; chạy `uvx prek update --freeze --cooldown-days 7`; nếu có thay đổi thì mở PR bằng `gh` với `GH_TOKEN: ${{ secrets.PR_TOKEN }}`. Bước đầu job kiểm `PR_TOKEN` rỗng thì `exit 1` kèm thông báo "đặt secret PR_TOKEN".
- [ ] **Step 5:** **Kiểm workflow**; commit `ci: thêm pre-commit và bump hook hằng tháng`; push; PR. Ghi vào report: `bump-pre-commit-hooks` chỉ chạy thật sau merge và sau khi có `PR_TOKEN`.

### Task 4: Playwright E2E

**Files:**
- Create: `apps/api/tests/e2e_app.py`, `apps/api/tests/test_e2e_app.py`, `apps/web/e2e/leaderboards.spec.ts`, `apps/web/playwright.config.ts`, `.github/workflows/playwright.yml`
- Modify: `apps/web/package.json` (devDependency `@playwright/test`, script `e2e`), `apps/web/AGENTS.md`

**Interfaces:**
- Produces: `e2e_app.app: FastAPI` (module-level, dùng với `uvicorn tests.e2e_app:app`), dựng bằng `create_app(sources=<nguồn giả từ tests/fixtures>)` và scheduler tắt.
- Consumes: `create_app(sources=...)` ở `apps/api/app/main.py:19`; `tests/fakes.py`.

- [ ] **Step 1: Test thất bại** `apps/api/tests/test_e2e_app.py::test_e2e_app_serves_card_json_shape`: `TestClient(e2e_app.app)` gọi endpoint danh sách leaderboard, khẳng định status 200 và các khoá khớp `test_card_json_shape_matches_web_contract`.
- [ ] **Step 2:** `cd apps/api && uv run pytest tests/test_e2e_app.py -v` → FAIL (`ModuleNotFoundError`).
- [ ] **Step 3:** Viết `tests/e2e_app.py` với `app` ở mức module, tái dùng nguồn giả có sẵn trong `tests/fakes.py`; không sửa `apps/api/app`.
- [ ] **Step 4:** Chạy lại test → PASS; chạy `uv run ruff check && uv run ruff format --check && uv run pytest` → xanh.
- [ ] **Step 5:** Thêm `@playwright/test` vào `apps/web`; `playwright.config.ts` có `webServer` hai mục: `uvicorn tests.e2e_app:app --port 5080` (cwd `apps/api`) và `npm run dev`; `baseURL: http://localhost:5173`; 1 shard.
- [ ] **Step 6:** Viết `e2e/leaderboards.spec.ts` có hai kiểm: trang leaderboard hiện ít nhất một thẻ từ nguồn giả; không có lỗi console. Chạy `cd apps/web && npx playwright install --with-deps chromium && npm run e2e` → PASS.
- [ ] **Step 7:** Tạo `playwright.yml`: trigger `push` nhánh `main`, `pull_request`, `workflow_dispatch`; dùng `dorny/paths-filter` (ghim SHA) giới hạn `apps/**` và chính file này; một job chạy `npm ci`, cài trình duyệt, `npm run e2e`, upload report khi thất bại.
- [ ] **Step 8:** `npm run lint && npm test && npm run build` trong `apps/web` → xanh; **kiểm workflow**; commit `test: thêm E2E Playwright cho trang leaderboard`; push; PR.

### Task 5: Docker

**Files:**
- Create: `apps/api/Dockerfile`, `apps/web/Dockerfile`, `compose.yml`, `compose.deploy.yml`, `.dockerignore`, `.github/workflows/test-docker-compose.yml`, `.github/workflows/deploy-docker-compose.yml`
- Modify: `AGENTS.md` (Commands: `docker compose up`), `.github/AGENTS.md`

**Interfaces:**
- Produces: service `api` (cổng 5080), `web` (cổng 5173 dev / 80 deploy); health URL `http://localhost:5080/api/...` (dùng một endpoint GET có sẵn trong `apps/api/app/leaderboards/endpoints.py`).

- [ ] **Step 1:** Viết `apps/api/Dockerfile` (image Python theo `.python-version`, cài bằng `uv sync --locked`, chạy `uvicorn app.main:...` như `make dev` đang làm; xem `Makefile`) và `apps/web/Dockerfile` (Node theo `.nvmrc`, build rồi phục vụ file tĩnh).
- [ ] **Step 2:** Viết `compose.yml` với `api` và `web`, volume cho `apps/api/data` (SQLite); `compose.deploy.yml` chỉ chứa phần ghi đè cho deploy.
- [ ] **Step 3:** Kiểm local: `docker compose build && docker compose up -d --wait api web` rồi `curl -f http://localhost:5080/<endpoint đã chọn>` → HTTP 200; `docker compose down -v`. Docker đã cài ở máy (`/usr/local/bin/docker`).
- [ ] **Step 4:** Tạo `test-docker-compose.yml`: trigger `push` nhánh `main` và `pull_request`; các bước build, up, `curl -f` backend và frontend, down; `timeout-minutes: 10`.
- [ ] **Step 5:** Tạo `deploy-docker-compose.yml`: chỉ `workflow_dispatch`, `runs-on: self-hosted`, `concurrency` không huỷ; env từ `secrets.*`/`vars.*`; ghi trong `.github/AGENTS.md` rằng workflow ngủ tới khi có runner.
- [ ] **Step 6:** **Kiểm workflow**; commit `ci: thêm Docker Compose và workflow test/deploy`; push; PR.

### Task 6: Release

**Files:**
- Create: `scripts/prepare_release.py`, `scripts/test_prepare_release.py`, `release-notes.md`, `.github/workflows/prepare-release.yml`, `.github/workflows/create-draft-release.yml`
- Modify: `.github/AGENTS.md`

**Interfaces:**
- Produces: CLI `python scripts/prepare_release.py prepare <patch|minor|major> [--date YYYY-MM-DD]`, `current-version`, `release-notes`; hàm `read_versions(root: Path) -> dict[str, str]` (khoá `api`, `web`) và `bump(version: str, kind: str) -> str`.

- [ ] **Step 1:** Đọc `scripts/prepare_release.py` của template (5.6 KB) để lấy cấu trúc `release-notes.md` và lệnh con.
- [ ] **Step 2: Test thất bại** (`scripts/test_prepare_release.py`, chạy bằng `uv run --with pytest pytest scripts`): `bump("0.1.0","minor") == "0.2.0"`; `bump("0.1.9","patch") == "0.1.10"`; `read_versions` trên thư mục tạm có hai version khác nhau → `SystemExit` với thông báo nêu cả hai giá trị; `prepare` thành công cập nhật cả `apps/api/pyproject.toml` và `apps/web/package.json` cùng một version và không ghi gì khi lệch.
- [ ] **Step 3:** Chạy → FAIL (`ModuleNotFoundError`).
- [ ] **Step 4:** Viết `scripts/prepare_release.py` đúng giao diện trên, sửa từ bản của template cho hai file version. Chạy test → PASS.
- [ ] **Step 5:** `release-notes.md` đầu tiên theo định dạng script hiểu; `python scripts/prepare_release.py current-version` → in `0.1.0`.
- [ ] **Step 6:** Tạo `prepare-release.yml` (`workflow_dispatch` có input `bump`, `date`) và `create-draft-release.yml` (PR đã merge có nhãn `release` → `gh release create --draft`). PR tạo bằng `GH_TOKEN: ${{ secrets.PR_TOKEN }}`; thiếu secret thì `exit 1` kèm thông báo.
- [ ] **Step 7:** **Kiểm workflow**; commit `ci: thêm quy trình release`; push; PR.

### Task 7: deploy.yml ngủ

**Files:**
- Create: `.github/workflows/deploy.yml`
- Modify: `.github/AGENTS.md`

**Interfaces:**
- Consumes: `CLOUDFLARE_API_TOKEN`, `CLOUDFLARE_ACCOUNT_ID`; `apps/api/wrangler.jsonc` (chỉ có sau khi `feat/cloudflare-deploy` merge).

- [ ] **Step 1:** Tạo `deploy.yml`: chỉ `workflow_dispatch`; job quyền `contents: read`; setup Node 22; `cloudflare/wrangler-action` ghim SHA, `workingDirectory: apps/api`, secret như trên. Bước đầu job kiểm `apps/api/wrangler.jsonc` tồn tại, nếu không thì `exit 1` với thông báo "chờ nhánh Cloudflare được merge".
- [ ] **Step 2:** **Kiểm workflow**. `.github/AGENTS.md`: ghi workflow ngủ, kích hoạt khi plan Cloudflare được duyệt; không thêm trigger `push`.
- [ ] **Step 3:** Commit `ci: thêm deploy.yml (chạy tay, chờ nhánh Cloudflare)`; push; PR.

### Task 8: Đồng bộ tài liệu và nghiệm thu

**Files:**
- Modify: `AGENTS.md` (Map dòng `.github/workflows/`, trỏ tới `.github/AGENTS.md`), `.github/AGENTS.md` (bảng đủ 15 workflow + secret/biến cần có)

- [ ] **Step 1:** Cập nhật bảng Map trong `.github/AGENTS.md` cho đủ workflow, kèm danh sách secret/biến (`PR_TOKEN`, `PROJECTS_TOKEN`, `PROJECT_URL`, `CLOUDFLARE_*`) và workflow đang ngủ (`deploy`, `deploy-docker-compose`, `add-to-project`).
- [ ] **Step 2:** `python3 .claude/skills/writing-for-agents/scripts/score_agents.py . --min 85` → exit 0.
- [ ] **Step 3:** Sau khi các PR đã merge: `gh workflow list` → đủ workflow; `gh run list --branch main --limit 20` → ghi vào report workflow nào đã chạy xanh, workflow nào chưa chạy thật và vì sao.
- [ ] **Step 4:** Commit `docs: đồng bộ AGENTS.md với bộ workflow`; PR.

---

## Self-review

- **Phủ spec:** nhóm 1 → Task 2, 3, 4; nhóm 2 → Task 5; nhóm 3 → Task 6; nhóm 4 → Task 1; nhóm 5 → Task 7; ràng buộc chung → Global Constraints; kiểm chứng và tài liệu → Task 8 và quy trình **kiểm workflow**. 15 file đủ: detect-conflicts, guard-dependencies, issue-manager, add-to-project (T1); test-backend, coverage-status (T2); pre-commit, bump-pre-commit-hooks (T3); playwright (T4); test-docker-compose, deploy-docker-compose (T5); prepare-release, create-draft-release (T6); deploy (T7); zizmor đã có. `ci.yml` giữ nguyên.
- **Chưa chắc, người xây quyết:** endpoint dùng cho health check trong Task 5; hook cụ thể trong Task 3; chi tiết `Dockerfile`.
- **Tỷ lệ:** chỉ có test và chữ ký cho phần Python; phần YAML mô tả quyết định thay vì chép file.
