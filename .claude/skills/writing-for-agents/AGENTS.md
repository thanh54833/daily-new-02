# Guide for agents — writing-for-agents

File này giải thích cách sửa `writing-for-agents` mà không gãy scoring, placement hay quy tắc ghi an toàn.
Mẫu theo `writing-command/AGENTS.md` và `init-deep/AGENTS.md`.

## What this skill contains

Skill viết và chấm điểm hệ `AGENTS.md` cho repo bất kỳ, tối ưu cho repo front-end dùng Impeccable và Superpowers. Có một bước script cơ học (`scripts/score_agents.py`) và một checklist judgment; chạy theo trigger `description`, chưa có command riêng.

Học từ `init-deep` (discovery song song, ma trận điểm vị trí), `create-agentsmd` (khung section) và 31 skill AGENTS.md bên thứ ba đã đọc (bộ lọc "không suy ra được", drift gate, ngân sách theo chuỗi, ledger khi bỏ dòng, diff trước khi ghi). Không copy: tạo `CLAUDE.md` song song nội dung, overwrite không hỏi, giới hạn dòng mâu thuẫn, chỉ thị commit-attribution.

## Key files

- `SKILL.md` — source of truth duy nhất cho workflow, bảng Templates, bảng Placement, Writing rules, quy tắc native (Impeccable, Superpowers).
- `references/templates-root.md`, `templates-api.md`, `templates-web.md`, `templates-testing.md` — một template cho mỗi nút (root, API/backend, app FE + `packages/ui` + `packages/tokens`, testing). Template lệch SKILL.md thì sửa cùng commit.
- `references/native.md` — giai đoạn Superpowers và tình huống Impeccable → chỗ nối trong repo. Tên lệnh Impeccable lấy từ `command-metadata.json` của skill `impeccable`.
- `references/config.md` — checklist config đi kèm (shim, hook, rules, một cổng verify, CI, ghim toolchain) và mẫu hook format.
- `references/rubric.md` — bảng điểm cơ học và 12 mục judgment. Trọng số phải khớp `scripts/score_agents.py`.
- `references/interop.md` — cách Claude Code nạp `AGENTS.md`/`CLAUDE.md`, lấy từ docs chính thức; kiểm lại khi Claude Code đổi.
- `scripts/score_agents.py` — stdlib, chỉ đọc, `--json`, `--candidates`, `--min`. Exit 0/1/2.
- `evals/evals.json`, `evals/triggers.json` — case kiểm hành vi và trigger.
- `CHANGELOG.md` — release notes, newest first.

## Rules for changes

- **Placement:** bảng điểm ở `SKILL.md` và hàm `candidate_scores` trong script phải giống nhau từng yếu tố. Đổi một bên → đổi bên kia cùng commit.
- **Scoring:** đổi trọng số/ngưỡng ở script → sửa bảng trong `references/rubric.md`. Script chỉ kiểm sự tồn tại và cấu trúc; thứ cần phán đoán (no-op, harmful precision, paraphrase `DESIGN.md`) ở checklist, không nhét vào regex.
- **Impeccable:** skill không viết `PRODUCT.md`/`DESIGN.md`; chỉ trỏ và gọi lệnh Impeccable. Tên lệnh lấy từ `impeccable.style/docs`; Impeccable đổi lệnh → sửa SKILL.md, templates và check `fe_native` trong script.
- **Một nhà cho mỗi luật:** lệnh/workflow ở root, stack ở file lồng của app, luật khi sửa file test ở `.claude/rules/testing-*.md`, thiết kế ở `DESIGN.md`. Template mới không được lặp luật đã có ở template khác.
- **Interop:** chính sách `CLAUDE.md` theo `references/interop.md`. Không thêm "luôn tạo CLAUDE.md" hay "không bao giờ tạo".
- **Safe-write:** giữ ba điều: file sẵn có hiện diff trước khi ghi, rule maintainer còn nguyên, mọi dòng bị bỏ nằm trong ledger.
- **Description:** frontmatter chỉ nêu trigger (`Use when...`), không tóm tắt workflow.
- **Length:** `SKILL.md` bị đọc mỗi lần fire. Cắt trước khi thêm; nội dung dài >100 dòng chuyển sang `references/`.
- **Eval:** mỗi hành vi mới hoặc bước đổi cần một case ở `evals/evals.json`; trigger mới cần case ở `triggers.json`.
- **History:** thêm note vào `CHANGELOG.md` cho mọi behavior change, kèm nguồn (baseline hoặc lỗi thật).
- **Version:** nếu repo có `agentic-os-lock.json`, giữ cùng version với heading đầu `CHANGELOG.md`.
- **Checks:** chạy `python3 scripts/score_agents.py` trên một repo FE mẫu và một repo không FE; xác nhận exit code đúng và không có false positive mới. Token bắt đầu bằng `/` không có đuôi file (route, slash command) và token chỉ là đuôi file (`.py`) không bị coi là đường dẫn; đường dẫn repo chết thật vẫn phải bị bắt.

## Writing style

Plain Language: mở bằng ý chính, câu ngắn, một term cho một khái niệm, `phải` cho requirement. Giữ nguyên identifier, command, path. Prose tiếng Việt, thuật ngữ kỹ thuật giữ tiếng Anh.

## Editing the skill

- Giữ YAML metadata hợp lệ; `name: writing-for-agents`.
- Skill này đã được kiểm theo `superpowers:writing-skills` (baseline không skill → viết → chạy lại). Sửa behavior thì lặp lại: chạy baseline trên thay đổi, rồi chạy lại.
- Không nâng trần dòng hay thêm section vì "cho đủ": mỗi dòng bị đọc ở mọi lần fire.
