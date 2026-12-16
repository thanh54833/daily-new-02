# Changelog — writing-for-agents

Một file duy nhất cho `.claude/skills/writing-for-agents/`, newest first. Prose tiếng Việt, thuật ngữ kỹ thuật giữ tiếng Anh.

## local-2026-12-16

- Initial release: viết, đặt vị trí, chấm điểm và audit hệ `AGENTS.md` cho repo; tối ưu cho repo FE dùng Impeccable và Superpowers.
- Nguồn học: `init-deep` (ma trận điểm vị trí), `create-agentsmd` (khung section), 31 skill AGENTS.md bên thứ ba đã tải về `.vaults/skills/agentsmd/` (bộ lọc "không suy ra được", drift gate, ngân sách theo chuỗi, ledger, diff trước khi ghi). `learn` không có trong máy nên không dùng.
- Baseline theo `superpowers:writing-skills` (2 subagent không có skill, repo FE giả: pnpm monorepo `apps/web`, `apps/api`, `packages/ui`, `packages/tokens` + `PRODUCT.md`, `DESIGN.md`, `.impeccable/surfaces/`): cả hai đạt khoảng 92/100 theo scorer, nhưng đều mắc cùng lỗi định tính được đưa vào skill: (1) chỉ viết `CLAUDE.md`, không có `AGENTS.md`; (2) không có `npx impeccable detect` hay hook; (3) không có vòng làm mới `DESIGN.md` bằng `/impeccable document`; (4) bỏ sót `packages/tokens` (điểm vị trí 7); (5) `packages/ui` chép lại luật của `DESIGN.md`; (6) một bên `@import` PRODUCT/DESIGN, bên kia dùng pointer, không có quy tắc; (7) phần Superpowers chỉ liệt kê tên skill, không nối lệnh Impeccable vào các giai đoạn; (8) không có cách đo chất lượng. Điểm tốt của baseline giữ lại thành yêu cầu: gotcha lấy từ bằng chứng thật (script trỏ file thiếu, eslint rỗng, `Button` placeholder).
- Thêm `scripts/score_agents.py` (stdlib, chỉ đọc): 6 nhóm điểm, `--candidates` cho điểm vị trí, `--json`, exit 0/1/2. Sửa 3 false positive thấy ở baseline: tham chiếu glob, tên file tương đối, dòng nói file chưa tồn tại một cách có chủ đích.
- Thêm `evals/evals.json` (10 case) và `evals/triggers.json` (10 trigger, 5 negative).
