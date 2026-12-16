# Đưa bộ workflow của full-stack-fastapi-template vào daily-new

Trạng thái: chờ duyệt. Chưa có code nào được viết.

## Ý định và lý do

Chủ repo muốn `daily-new` đạt mức "chuẩn chỉnh giống" `fastapi/full-stack-fastapi-template`: có đủ bộ 15 workflow của template (test, pre-commit, E2E, release, deploy, quản lý issue/PR), không chỉ CI và CodeQL như hiện nay. Chủ repo đã chọn cách A: đưa cả 15 file vào rồi sửa cho chạy được, dù đã được cảnh báo rằng cách này kéo theo việc thêm công cụ nền (Docker, Playwright, script release). Quyết định này đã chốt, không bàn lại.

## Mục tiêu, không-mục-tiêu, phản-mục-tiêu

Mục tiêu:
- Đủ 15 workflow trong `.github/workflows/`, mỗi file chạy được trên repo này hoặc cố ý ngủ (chỉ chạy tay) và có ghi rõ.
- Giữ chuẩn hiện có của repo: ghim action theo SHA, `permissions: {}` ở cấp workflow, `persist-credentials: false`, `timeout-minutes`, zizmor xanh.
- Ngôn ngữ tài liệu: tiếng Việt, giống `AGENTS.md`.

Không-mục-tiêu:
- Không đổi stack ứng dụng. Giữ SQLite, `npm`, `uv`; không thêm Postgres, Alembic, Bun, mailpit, adminer của template.
- Không viết tính năng sản phẩm mới.
- Không quyết định đích deploy cuối cùng (Cloudflare hay nơi khác); spec migration vẫn là nguồn quyết định.

Phản-mục-tiêu (coi như thất bại dù có file):
- Workflow luôn đỏ hoặc bị bỏ qua mà không ai biết.
- Làm yếu bảo mật hiện có: bỏ ghim SHA, nới quyền, hoặc thêm `# zizmor: ignore` không lý do.
- Một workflow có đặc quyền (`pull_request_target`) checkout hoặc chạy code của PR.

## Ràng buộc

- Repo `thanh54833/daily-new-02` là public, nhánh mặc định `main`. Template dùng `master`, `frontend/`, `backend/`, `bun`; repo này dùng `main`, `apps/web`, `apps/api`, `npm`.
- `make verify` và `ci.yml` phải còn khớp nhau (`.github/AGENTS.md`). Mọi thay đổi lệnh kiểm tra sửa cả hai trong cùng commit.
- Python ghim ở `apps/api/.python-version`, Node ở `apps/web/.nvmrc`; workflow đọc đúng hai file này.
- Một phiên khác đang làm trên nhánh `feat/cloudflare-deploy` (đổi `apps/api/pyproject.toml`, `.python-version`). Công việc này làm trên nhánh riêng `feat/template-workflows`, trong worktree riêng, để không đè lên phiên đó.
- Không commit secret; secret và biến dùng `secrets.*` / `vars.*` và được liệt kê trong tài liệu.

## Các cách làm đã cân nhắc

- **A, chọn:** đưa đủ 15 file, sửa cho hợp repo, thêm công cụ nền cần thiết. Được: giống template nhất. Mất: phải thêm Docker, Playwright, script release.
- **B, không chọn:** làm theo giai đoạn, chỉ thêm workflow khi đã có công cụ nền. Đã được đề xuất nhưng chủ repo chọn A.
- **C, không chọn:** chỉ lấy `detect-conflicts` và `pre-commit`.

## Quyết định thiết kế (lời của chủ repo là A; phần dưới là quyết định của tôi)

Mỗi dòng "Quyết định của tôi" là một đề xuất để chủ repo sửa, không phải điều đã thoả thuận.

### Nhóm 1: test và kiểm tra
| Workflow | Cách làm | Quyết định của tôi |
|---|---|---|
| `test-backend.yml` | Chạy `pytest` có coverage cho `apps/api`, đẩy artifact coverage | Không dùng Docker/Postgres/mailpit vì app dùng SQLite. `ci.yml` giữ nguyên để khớp `make verify`; hai workflow cùng chạy pytest, coi như trùng có chủ ý. |
| `coverage-status.yml` | Đọc artifact của `test-backend` rồi báo status | Giữ điều kiện repo public; thay điều kiện `fastapi/...` bằng `thanh54833/daily-new-02`. |
| `pre-commit.yml` | Chạy hook trên PR | Thêm `.pre-commit-config.yaml` (ruff check/format, ESLint cho `apps/web`, kiểm file thừa/khoảng trắng/JSON/YAML) và chạy bằng `prek`, như template. |
| `bump-pre-commit-hooks.yml` | Hằng tháng nâng phiên bản hook, mở PR | Đổi điều kiện `repository_owner` sang `thanh54833`. |
| `playwright.yml` | E2E, chạy khi `apps/**` đổi | Viết một bộ smoke test nhỏ cho trang leaderboard với nguồn dữ liệu giả; không chạy lên dịch vụ thật. Bỏ shard 4 của template, dùng 1 shard. |

### Nhóm 2: Docker
| Workflow | Cách làm | Quyết định của tôi |
|---|---|---|
| `test-docker-compose.yml` | Build và kiểm `curl` health | Thêm `Dockerfile` cho `apps/api` và `apps/web`, `compose.yml` tối thiểu (api + web, không DB). Đây là phần mới lớn nhất; làm cuối cùng. |
| `deploy-docker-compose.yml` | Deploy lên runner tự host | Chỉ `workflow_dispatch`, kèm `compose.deploy.yml`. Repo chưa có self-hosted runner nên workflow ngủ cho tới khi có. |

### Nhóm 3: release
| Workflow | Cách làm | Quyết định của tôi |
|---|---|---|
| `prepare-release.yml`, `create-draft-release.yml` | Tăng version, ghi `release-notes.md`, mở PR nhãn `release`, tạo draft release | Sao `scripts/prepare_release.py` của template và sửa cho `apps/api/pyproject.toml` + `apps/web/package.json`; thêm `release-notes.md`. Hai nơi giữ cùng một version. |

### Nhóm 4: quản lý PR và issue
| Workflow | Quyết định của tôi |
|---|---|
| `detect-conflicts.yml` | Dùng như template; đổi `master` thành `main`. |
| `guard-dependencies.yml` | Áp cho `apps/api/pyproject.toml`, `apps/api/uv.lock`, `apps/web/package.json`, `apps/web/package-lock.json`; cho phép chủ repo và `dependabot[bot]`. Chỉ đọc metadata, không checkout code PR. |
| `issue-manager.yml` | Đổi `repository_owner` sang `thanh54833`. |
| `add-to-project.yml` | Bọc bằng `vars.PROJECT_URL`; bỏ qua khi biến chưa đặt. Cần `secrets.PROJECTS_TOKEN` khi dùng. |

### Nhóm 5: deploy
`deploy.yml` của template đẩy lên FastAPI Cloud. Cổng quyết định deploy của repo còn mở (spec Cloudflare), nên đây là câu hỏi của chủ repo: xem "Còn thiếu".

### Chung cho mọi file
- Ghim action theo SHA đầy đủ kèm comment phiên bản; template dùng tag.
- Mọi job có `timeout-minutes` và quyền tối thiểu.
- Bước "Dump GitHub context" của template in toàn bộ context ra log; bỏ đi trong bản này vì repo public.
- Bước tạo PR dùng `tiangolo/pr-submit` (cần GitHub App). Thay bằng token mặc định; PR do token mặc định tạo không kích hoạt CI, ghi chú rõ giới hạn này.
- Dependabot đã có ecosystem `github-actions`, tự cập nhật các SHA mới.

## Việc để lại cho người xây

- Chọn hook cụ thể trong `.pre-commit-config.yaml` và thứ tự chạy.
- Nội dung smoke test Playwright và cách khởi động API với nguồn giả.
- Chi tiết `Dockerfile`, `compose.yml`, `compose.deploy.yml`.
- Cách sửa `prepare_release.py` cho hai file version.
- Thứ tự commit và cách chia PR; đề xuất một PR cho mỗi nhóm.

## Cách kiểm chứng

- Mọi thay đổi trong `.github/**` kích hoạt zizmor; zizmor phải xanh.
- `make verify` và CI giữ xanh.
- Mỗi workflow mới được chạy thật một lần (đẩy nhánh hoặc `gh workflow run`) và ghi kết quả; workflow ngủ ghi rõ vì sao chưa chạy được.
- Cập nhật `.github/AGENTS.md` và Map ở `AGENTS.md` gốc cho khớp.

## Kết quả tra cứu (2026-12-16)

Những điều dưới đây đã kiểm trên repo và template, thay cho các câu hỏi mở trước đó.

- **Đích deploy: Cloudflare, đã chốt.** Spec migration ghi cổng quyết định "deploy sớm để đo: CÓ", CI deploy bằng `cloudflare/wrangler-action` (Node 22+), và hai secret `CLOUDFLARE_ACCOUNT_ID`, `CLOUDFLARE_API_TOKEN` đã có trong repo. Quyết định của tôi: `deploy.yml` thay bước `fastapi deploy` bằng `wrangler-action`, chỉ `workflow_dispatch` (spec cấm agent tự deploy khi chưa được phép), và chỉ chạy được sau khi `wrangler.jsonc` và plan Cloudflare từ nhánh `feat/cloudflare-deploy` được merge vào `main`. Trước đó workflow ngủ và ghi rõ trong `.github/AGENTS.md`.
- **Docker: thuộc phạm vi cách A.** Thêm `Dockerfile` cho `apps/api` và `apps/web`, `compose.yml` tối thiểu (không DB). `deploy-docker-compose` ngủ vì chưa có self-hosted runner.
- **Token tạo PR: không dùng được `tiangolo/pr-submit`.** Nó là dịch vụ do FastAPI Cloud host, cấp token cho GitHub App cài trên repo của template. Repo này đang đặt `can_approve_pull_request_reviews: false`, nên `GITHUB_TOKEN` cũng không tạo được PR. Hai workflow tạo PR (`prepare-release`, `bump-pre-commit-hooks`) cần một trong hai: secret `PR_TOKEN` (PAT fine-grained, quyền `contents` và `pull-requests` ghi), hoặc bật "Allow GitHub Actions to create pull requests" ở Settings → Actions. PR do `GITHUB_TOKEN` tạo không kích hoạt CI. Workflow đọc `secrets.PR_TOKEN || github.token`.
- **Nhánh mặc định là `main`.** `AGENTS.md` đã sửa từ trước. `main` chưa bật branch protection nên không có required check chặn merge.
- **Coverage không đụng `pyproject.toml`.** `test-backend.yml` chạy `uv run --with pytest-cov pytest --cov`, nên không thêm dependency, không xung đột với nhánh `feat/cloudflare-deploy` (đang sửa `apps/api/pyproject.toml`). `ci.yml` giữ nguyên để khớp `make verify`.
- **Playwright không cần sửa `apps/api/app`.** `create_app(sources=...)` đã nhận nguồn giả và có `LEADERBOARD_SCHEDULER_ENABLED=false`. Thêm một entry riêng cho E2E (ví dụ `apps/api/tests/e2e_app.py`) dựng app với nguồn giả từ `tests/fixtures`. Hợp đồng JSON giữ nguyên. Web dev proxy đọc `API_URL` nên trỏ được tới entry này.
- **Cách kiểm các workflow chỉ chạy từ nhánh mặc định.** `coverage-status` (`workflow_run`), `detect-conflicts`, `guard-dependencies`, `issue-manager`, `add-to-project` (`pull_request_target`) và lịch hằng tháng chỉ chạy khi file đã nằm trên `main`. Chúng được kiểm sau khi PR nhóm tương ứng merge; trong lúc đó dùng `workflow_dispatch` (nếu có) và zizmor trên nhánh. Báo cáo ghi rõ workflow nào đã chạy thật và workflow nào chưa.

## Quyết định của chủ repo (2026-12-16)

Chủ repo chọn làm theo đề xuất của tôi cho cả ba câu:
1. **Quyền tạo PR:** dùng secret `PR_TOKEN` (PAT fine-grained, quyền `contents` và `pull-requests` ghi). Chủ repo tự tạo PAT và thêm secret; agent không tạo được. Cho tới khi secret có, `prepare-release` và `bump-pre-commit-hooks` rơi về `github.token` và sẽ không tạo được PR; ghi rõ trong `.github/AGENTS.md`.
2. **`add-to-project`:** không có project board. Workflow bỏ qua khi `vars.PROJECT_URL` chưa đặt, và được ghi rõ trong `.github/AGENTS.md`.
3. **`deploy.yml`:** để ngủ (`workflow_dispatch`), không chờ nhánh `feat/cloudflare-deploy`.
