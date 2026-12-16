# GitHub Actions cho dự án FastAPI + React (2026)

> Ngày tổng hợp: 2026-12-16
> Nguồn: đọc trực tiếp các file trong `.github/workflows` của [fastapi/full-stack-fastapi-template](https://github.com/fastapi/full-stack-fastapi-template) qua `gh api`, và của [agentclientprotocol/agent-client-protocol](https://github.com/agentclientprotocol/agent-client-protocol) để đối chiếu cách đặt permission/pin SHA.
> Giới hạn: "dùng nhiều nhất" được lấy theo **số sao** (46.481 sao, 9.263 fork, cập nhật 2026-12-09), vì GitHub không công bố mức độ dùng của từng workflow. Với 8 file ngắn (zizmor, guard-dependencies, coverage-status, prepare-release, create-draft-release, detect-conflicts, issue-manager, add-to-project) mình chỉ đọc 45 dòng đầu; `actions.lock` chưa mở. Mục nào là suy luận có ghi "(suy luận)".
> Bổ trợ cho [fastapi-best-practices-2026.md](./fastapi-best-practices-2026.md) và [react-best-practices-2026.md](./react-best-practices-2026.md).

## 1. Chọn mẫu tham chiếu

| Repo | Sao | Cập nhật cuối | Ghi chú |
|---|---|---|---|
| fastapi/full-stack-fastapi-template | 46.481 | 2026-12-09 | FastAPI, React, SQLModel, PostgreSQL, Vite, Tailwind, shadcn/ui, Docker Compose; do chính FastAPI duy trì |
| Buuntu/fastapi-react | 2.586 | 2023-10-06 | Cookiecutter, không còn được cập nhật |
| vstorm-co/full-stack-ai-agent-template | 2.032 | 2026-12-16 | FastAPI + Next.js (không phải React SPA) |

Chọn `fastapi/full-stack-fastapi-template` làm chuẩn: nhiều sao nhất cách biệt rất xa, còn được duy trì, và đúng stack FastAPI + React.

## 2. Bộ workflow của mẫu (16 file)

### Test và chất lượng
| File | Kích hoạt | Làm gì |
|---|---|---|
| `test-backend.yml` | push `master`, PR | `docker compose up -d --wait db mailpit`, migrate bằng `scripts/prestart.sh`, chạy pytest bằng `uv`. `coverage report --fail-under=90`. Upload coverage HTML làm artifact. Timeout 5 phút |
| `playwright.yml` | push `master`, PR, chạy tay (có tmate debug) | Job `changes` dùng `dorny/paths-filter` (đổi `backend/**`, `frontend/**`, `.env`, `compose*.yml`). Job test chia **4 shard** (`--shard=i/4`), `--fail-on-flaky-tests`, `--trace=retain-on-failure`. Gen client OpenAPI trước khi chạy. Job `merge-playwright-reports` gộp blob report thành HTML. Job `alls-green-playwright` làm check duy nhất cho branch protection |
| `test-docker-compose.yml` | push `master`, PR | Build compose, prestart, `curl` health-check backend và frontend |
| `pre-commit.yml` | PR | Chạy `prek` (thay pre-commit) trên diff của PR. Nếu hook tự sửa file thì bot commit và push lại, trừ PR từ fork và dependabot |
| `zizmor.yml` | push `master`, PR | Lint bảo mật cho chính các workflow, upload SARIF lên code scanning |
| `guard-dependencies.yml` | `pull_request_target` khi đổi `pyproject.toml`/`uv.lock` | Chỉ cho MEMBER/OWNER hoặc dependabot sửa dependency; PR khác bị comment và tự đóng |
| `coverage-status.yml` | `workflow_run` sau Test Backend | Đặt commit status coverage lên PR (qua `tiangolo/artifact-viewer`) |

### Deploy và release
| File | Kích hoạt | Làm gì |
|---|---|---|
| `deploy.yml` | push `master`, chạy tay | Build frontend bằng Bun (`VITE_API_URL=""`), migrate DB, `uv run fastapi deploy` lên FastAPI Cloud |
| `deploy-docker-compose.yml` | chạy tay | Self-hosted runner: build, prestart, `up -d`. `concurrency` không huỷ run đang chạy |
| `prepare-release.yml` | chạy tay (chọn patch/minor/major) | Chuẩn bị release bằng `scripts/prepare_release.py` |
| `create-draft-release.yml` | PR merge có label `release` | Tạo draft release từ release notes |

Hai file `deploy*` có `if: github.repository != 'fastapi/full-stack-fastapi-template'`: chỉ chạy ở repo tạo từ template.

### Bảo trì repo
`bump-pre-commit-hooks.yml` (cron hằng tháng, `prek update --freeze --cooldown-days 7`, mở PR), `detect-conflicts.yml` (gắn label `conflicts`), `issue-manager.yml` (cron hằng ngày), `add-to-project.yml` (đưa issue/PR vào project). Ba file sau chỉ chạy khi `repository_owner == 'fastapi'`.

## 3. Mẫu chung rút ra

1. **Toolchain**: `uv` cho Python (`setup-uv`, `.python-version`), `bun` cho frontend (`setup-bun`, ghim phiên bản).
2. **Test trên dịch vụ thật**: Postgres và mail qua Docker Compose, không mock DB.
3. **Chỉ chạy E2E khi cần**: `paths-filter` + job tổng hợp `alls-green` để branch protection không kẹt khi job bị skip.
4. **Shard E2E**: 4 phần song song, `fail-fast: false`, gộp báo cáo sau cùng.
5. **Ngưỡng coverage cứng** (90%) và artifact báo cáo.
6. **Permission tối thiểu**: `permissions: {}` ở cấp workflow, cấp quyền riêng từng job; `persist-credentials: false`; `timeout-minutes` ở mọi job.
7. **Bảo mật workflow**: zizmor, comment `zizmor: ignore[...]` kèm lý do cho `pull_request_target`/`workflow_run`; `pull_request_target` chỉ đọc metadata, không checkout code PR.
8. **Token bot**: dùng GitHub App token (`tiangolo/pr-push`, `pr-submit`) để commit/PR do bot tạo vẫn kích hoạt workflow khác. Cùng ý với `release-plz`/`sync-registry` bên agent-client-protocol.
9. **Điều kiện chủ repo**: `github.repository_owner == '...'` để fork không chạy job riêng của dự án.
10. **Concurrency**: huỷ run cũ cho PR; deploy thì `cancel-in-progress: false`.

## 4. Áp dụng cho `daily-new` (suy luận)

Repo này là .NET 10 + React 19/Vite, **không phải FastAPI**, và `.github` đang rỗng. Các mẫu trên chuyển sang như sau:

| Mẫu của template | Tương đương ở `daily-new` |
|---|---|
| `test-backend.yml` | `dotnet test` trong `apps/api`, `actions/setup-dotnet` (cache NuGet). Bỏ Postgres vì dùng SQLite và `ApiFactory` không cần mạng |
| Frontend lint/test/build | `npm ci`, `npm run lint`, `npm test`, `npm run build` trong `apps/web` (hiện template dùng Bun, repo này dùng npm) |
| `playwright.yml` | Chưa có Playwright; thêm khi cần E2E. Giữ `paths-filter` và shard nếu bộ test lớn |
| Design check | `npx impeccable detect apps/web/src` theo AGENTS.md |
| `pre-commit.yml` | Chưa có hook; có thể bắt đầu từ lint + format check |
| `zizmor.yml` | Dùng được nguyên, không phụ thuộc ngôn ngữ |
| Permission/SHA pin | Áp dụng nguyên: `permissions: {}`, ghim SHA, `timeout-minutes` |
| `alls-green` | Hữu ích khi dùng `paths-filter` để job skip không chặn merge |
| Deploy | Chưa có đích deploy; chưa nên thêm |

Bộ tối thiểu đề xuất: `ci.yml` với 3 job (`api`, `web`, `design-check`) + `zizmor.yml`. Chưa tạo file nào; cần bạn xác nhận trước vì AGENTS.md ghi rõ chưa có CI.

## 5. Còn thiếu / chưa kiểm chứng

- Chưa đọc phần sau dòng 45 của 8 workflow ngắn, và chưa mở `actions.lock`.
- Chưa so với các template khác (ví dụ các repo FastAPI + React nhỏ hơn) để xem phần nào là thông lệ chung, phần nào chỉ riêng FastAPI team (ví dụ `tiangolo/*` actions, FastAPI Cloud).
- Số sao và ngày cập nhật là số liệu tại 2026-12-16.
