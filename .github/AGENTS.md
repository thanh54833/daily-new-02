# .github

CI, lint workflow, quét mã và Dependabot. Lệnh kiểm tra của app nằm ở `AGENTS.md` gốc; file này chỉ nói cách sửa workflow.

## Map
| Path | Chứa gì |
|---|---|
| `workflows/ci.yml` | Job `api` và `web`; chạy đúng các lệnh của `make verify` |
| `workflows/zizmor.yml` | Lint workflow; chỉ chạy khi `.github/**` đổi hoặc `workflow_dispatch` |
| `workflows/codeql.yml` | CodeQL cho `python` và `javascript-typescript`; push/PR lên `main` và lịch thứ Hai hằng tuần |
| `workflows/test-backend.yml` | Chạy pytest có coverage cho `apps/api` (ngưỡng 90%); `pytest-cov` thêm bằng `--with`, không nằm trong `pyproject.toml` |
| `workflows/coverage-status.yml` | Báo coverage lên PR qua `workflow_run`; chỉ chạy khi đặt `vars.ARTIFACT_VIEWER_ENABLED=true` (dùng dịch vụ artifact-viewer của FastAPI Cloud) |
| `workflows/pre-commit.yml` | Chạy `uvx prek run --all-files` trên PR (cấu hình ở `.pre-commit-config.yaml`; typos cho tiếng Việt ở `_typos.toml`) |
| `workflows/bump-pre-commit-hooks.yml` | Hằng tháng nâng hook và mở PR; cần secret `PR_TOKEN`, thiếu thì job báo lỗi |
| `workflows/playwright.yml` | E2E Playwright cho `apps/web` với API giả; chỉ chạy khi `apps/**` đổi (hoặc chạy tay) |
| `workflows/test-docker-compose.yml` | Build `compose.yml`, `up --wait`, `curl` API (`/health`) và web (`:8080`, proxy `/api`) |
| `workflows/deploy-docker-compose.yml` | Chỉ chạy tay, cần self-hosted runner (repo chưa có, workflow ngủ); dùng `compose.deploy.yml` |
| `workflows/prepare-release.yml` | Chạy tay: tăng phiên bản trong `release-notes.md` và mở PR nhãn `release`; cần secret `PR_TOKEN` |
| `workflows/create-draft-release.yml` | PR nhãn `release` merge xong thì tạo draft release từ `release-notes.md` |
| `workflows/deploy.yml` | Deploy lên Cloudflare (Worker + D1 + web tĩnh) khi push `main` hoặc chạy tay từ `main`; chạy lại lint/test/build rồi stage (`apps/api/scripts/stage-worker.sh`), tạo D1 nếu thiếu, áp migration, `pywrangler deploy`. Token Cloudflare chỉ ở ba bước wrangler. Merge vào `main` = deploy thật |
| `workflows/detect-conflicts.yml` | Gắn nhãn `conflicts` cho PR xung đột; `pull_request_target`, không checkout code PR |
| `workflows/guard-dependencies.yml` | Đóng PR của người ngoài sửa `pyproject.toml`, `uv.lock`, `package.json`, `package-lock.json`; cho qua chủ repo và `dependabot[bot]` |
| `workflows/issue-manager.yml` | Tự đóng issue/PR theo nhãn; chỉ chạy khi `repository_owner` là `thanh54833` |
| `workflows/add-to-project.yml` | Thêm issue/PR vào project board; bỏ qua khi `vars.PROJECT_URL` rỗng (hiện chưa có board) |
| `dependabot.yml` | Ba ecosystem: `github-actions`, `npm` (`/apps/web`), `uv` (`/apps/api`) |

## Khi sửa workflow
- Ghim mọi `uses:` theo SHA đầy đủ kèm comment phiên bản (`# v7.0.1`); lấy SHA bằng `gh api repos/<owner>/<repo>/commits/<tag> -q .sha`. Dependabot cập nhật cả SHA lẫn comment.
- Đặt `permissions: {}` ở cấp workflow, rồi cấp quyền tối thiểu ở từng job (`contents: read`; chỉ CodeQL thêm `security-events: write`).
- Mọi bước checkout có `persist-credentials: false`.
- Đặt `timeout-minutes` cho mọi job.
- Sửa lệnh trong `ci.yml` thì sửa cả `make verify` (`Makefile`) trong cùng commit; hai bên phải giống nhau.
- Sửa bất kỳ file nào trong `.github/**` sẽ kích hoạt zizmor; xem kết quả bằng `gh run list --workflow=zizmor`.
- Chạy tay một workflow bằng `gh workflow run <tên>`; chỉ workflow có `workflow_dispatch` mới chạy được.

## Gotchas
- Nhánh mặc định là `main`; CodeQL chỉ chạy trên `main`, còn CI chạy ở mọi nhánh.
- Dependabot đặt `cooldown` 7 ngày và gom bản minor/patch thành một PR; PR bump lớn (vd `vitest` 5) có thể kéo theo PR khác lỗi `npm ci` vì peer dependency, nên gộp theo thứ tự.
- Python và Node ghim ở `apps/api/.python-version` và `apps/web/.nvmrc`; workflow đọc đúng hai file này, không ghi số phiên bản trong YAML.
- Workflow `pull_request_target` và `workflow_run` chỉ chạy từ file đã nằm trên `main`; kiểm thật sau khi merge, trước đó chỉ có zizmor.
- Phiên bản release chỉ nằm trong `release-notes.md` (không đồng bộ vào `pyproject.toml`/`package.json`); script `scripts/prepare_release.py` dùng stdlib, test bằng `uv run --with pytest pytest scripts`, CI chưa chạy bộ test này.

## Secret và biến
| Tên | Dùng ở | Ghi chú |
|---|---|---|
| `secrets.PR_TOKEN` | `prepare-release`, `bump-pre-commit-hooks` | PAT fine-grained, quyền `contents` và `pull-requests` ghi; chủ repo tự tạo. Thiếu thì hai job báo lỗi. PR do token này tạo mới kích hoạt CI |
| `secrets.CLOUDFLARE_API_TOKEN`, `secrets.CLOUDFLARE_ACCOUNT_ID` | `deploy` | Đã có trong repo |
| `secrets.PROJECTS_TOKEN`, `vars.PROJECT_URL` | `add-to-project` | Tuỳ chọn; chưa đặt thì workflow bỏ qua |
| `vars.ARTIFACT_VIEWER_ENABLED` | `coverage-status`, `test-backend` | `true` để đẩy coverage lên artifact-viewer; mặc định tắt |
- Repo public nên GitHub chặn `pull_request_target` mặc định (run báo `startup_failure`). Policy Actions "Allow pull_request_target" (Settings → Actions → Policies) mở trigger này riêng cho `detect-conflicts`, `guard-dependencies`, `issue-manager`, `add-to-project`; workflow `pull_request_target` mới phải thêm đường dẫn vào policy này, nếu không sẽ lỗi khởi động.
