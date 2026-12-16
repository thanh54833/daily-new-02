# Superpowers + skill UI/UX + TDD: cách cộng đồng làm hiệu quả nhất

> Ngày tổng hợp: 2026-12-16
> Phương pháp: WebSearch (2 truy vấn), đọc trực tiếp 3 nguồn qua agent-reach (DEV "The Eyes Have It", Builder.io TDD with AI, repo superpowers-extensions), GitHub search.
> **Giới hạn:** Reddit không truy cập được (kênh báo UPSTREAM_BROKEN, thiếu thành phần cài đặt), nên **không có dữ liệu thảo luận Reddit**. Không tìm thấy tài liệu chính thức mô tả quy trình Superpowers + frontend-design + Playwright; tất cả là blog, listicle, repo cộng đồng. Chưa chạy thử quy trình nào trên dự án thật.

## 1. Kết luận ngắn

Cộng đồng hội tụ về cùng một mô hình ba lớp:

1. **Process**: Superpowers (brainstorm → plan → TDD → verify → review).
2. **Design**: một skill thiết kế (frontend-design, hoặc skill sinh *design contract/design system*) chạy **trước khi code** và **audit sau khi code**.
3. **Mắt cho agent**: Playwright MCP, Claude in Chrome (`claude --chrome`) hoặc Storybook + screenshot để agent tự nhìn kết quả.

TDD kiểm hành vi; "đẹp" được kiểm bằng vòng screenshot + critique, không bằng unit test.

## 2. Bằng chứng từ cộng đồng

### 2.1 Vòng phản hồi thị giác là phần còn thiếu
- Một dev 10 năm kinh nghiệm viết rằng UI là phần khó chịu nhất khi dùng LLM, vì vòng phản hồi "mô tả bằng lời" hỏng (agent hỏi lại, sửa lệch, thêm `!important`). Giải pháp của họ: cho agent **mắt** qua `claude --chrome` (chụp màn hình, đổi viewport, click, kiểm tra breakpoint responsive). Cần dev server đang chạy; hot reload hoạt động tốt. Nguồn: [The Eyes Have It](https://dev.to/ashmortar/the-eyes-have-it-closing-the-agentic-design-loop-3819).
- Playwright MCP với vòng screenshot → so sánh → sửa, và quy tắc trong `AGENTS.md` bắt buộc xác minh UI bằng screenshot. (Tổng hợp từ kết quả search.)
- Skill `visual-test` của Fluent UI: mở Storybook story, chụp bằng playwright-cli, thử hover và nhiều độ rộng: [SKILL.md](https://raw.githubusercontent.com/microsoft/fluentui/master/.agents/skills/visual-test/SKILL.md).

### 2.2 Red-green-refactor hợp với agent, nhưng chỉ cho hành vi
- Builder.io: test nhị phân là mục tiêu rõ ràng nhất cho AI; thay vì "làm nút login", đưa bộ test mô tả các state (disabled, loading, error) làm đích. Nguồn: [Test-Driven Development with AI](https://www.builder.io/blog/test-driven-development-ai).
- Paper TDDev (arXiv 2605.17242) báo cải thiện 34–48 điểm phần trăm chất lượng sinh code so với không TDD. **Lưu ý:** nghiên cứu về sinh cả web app, không phải component design system. Nguồn: [arXiv](https://arxiv.org/html/2605.17242v1).
- Cảnh báo từ một bài: AI có thể sinh UI vượt lint và test chức năng nhưng vẫn lỗi hiển thị chỉ thấy trên trình duyệt. Do đó cần kiểm tra thị giác riêng.

### 2.3 Cho agent biết component đã có
- Storybook MCP giúp agent **tái dùng component sẵn có** thay vì tự phát minh, và dùng ít token hơn: [storybook.js.org/ai](https://storybook.js.org/ai), [LogRocket](https://blog.logrocket.com/storybook-mcp-component-libraries/).
- Khuyến cáo: không nạp cả thư mục components; chỉ đưa component đang làm, con trực tiếp và file test của nó.
- Chạy test sau **mỗi lần sửa file**.

### 2.4 Design contract trước, audit sau
Repo [superpowers-extensions](https://github.com/MarcelRoozekrans/superpowers-extensions) (cộng đồng, không chính thức) gồm các skill đáng tham khảo:
- `ui-design-system`: sinh `docs/design/MASTER.md` trước khi code frontend (chọn từ 134 tham chiếu thực tế, hoặc 7 câu hỏi, hoặc nhanh), kèm checklist anti-slop.
- `ui-workflow`: `ui-phase` tạo **UI design contract** trước khi implement; `ui-review` audit sau bằng 3 lớp (tuân thủ contract, quét anti-slop, critique 5 chiều).
- `regression-test`: dùng Playwright MCP kết hợp chạy bộ test hiện có với kiểm tra thị giác/chức năng bằng AI.
- `pre-push-review`: gate PASS/FAIL trước khi push.
Đây là mẫu cấu trúc rất sát yêu cầu của bạn, nhưng là dự án cá nhân; đánh giá trước khi dùng.

### 2.5 Cảnh báo xung đột workflow
Một bài cảnh báo chạy Superpowers cùng một hệ process khác có thể tạo hai workflow cạnh tranh cho cùng yêu cầu. Chọn **một** hệ process (Superpowers) và chỉ thêm skill design/verify bổ trợ.

## 3. Quy trình đề xuất (tổng hợp từ các nguồn trên)

| Bước | Skill / công cụ | Đầu ra |
|---|---|---|
| 0. Thiết lập một lần | `CLAUDE.md`, token, Storybook MCP, Playwright MCP, design context (`DESIGN.md`/`MASTER.md`) | Ngữ cảnh cố định |
| 1. Brainstorm | `superpowers:brainstorming` | Luồng, state (loading/empty/error/disabled), responsive |
| 2. Design contract | skill design (frontend-design / Impeccable / ui-phase) | Hướng thị giác, token dùng, component tái dùng |
| 3. Plan | `superpowers:writing-plans` | Mỗi task nêu component sẵn có, token, state, tiêu chí a11y |
| 4. TDD hành vi | `superpowers:test-driven-development` | RED: role/label query, mọi state, bàn phím, axe; GREEN: code tối thiểu |
| 5. Vòng thị giác | Playwright MCP / `claude --chrome` / Storybook screenshot | Ảnh mobile + desktop, sửa lệch |
| 6. Audit thiết kế | `critique`/`audit` (Impeccable) hoặc `ui-review` | Danh sách lỗi xếp theo mức độ |
| 7. Verify | `superpowers:verification-before-completion` | test, lint, typecheck, build đã chạy thật |
| 8. Review | `superpowers:requesting-code-review` (+ `pre-push-review`) | PASS/FAIL |

## 4. Thực hành tốt (đúc kết)

- Viết test bằng **role/label**, không bằng class CSS; không test pixel trong unit test.
- Đưa **mọi state** vào test ngay từ RED (đây là chỗ UX hay bị bỏ sót).
- Cho agent **nhìn** kết quả sau mỗi thay đổi lớn, ở ít nhất mobile và desktop.
- Giữ ngữ cảnh gọn: component đang làm + con trực tiếp + test, không nạp cả thư viện.
- Visual regression (`toHaveScreenshot` của Playwright) chỉ bật khi baseline ổn định; screenshot do AI đánh giá có thể bỏ sót lỗi, nên người vẫn xem lại.
- Chặn bằng máy những gì có thể: ESLint (cấm giá trị thô), gate token, axe trong CI.
- Một hệ process, một skill thẩm mỹ chính.
- Với subagent: ghi đường dẫn design context và danh sách component vào prompt từng task (kiến thức nền, subagent không tự thừa hưởng).

## 5. Mẫu `CLAUDE.md`

```
UI work:
- Follow superpowers: brainstorm -> plan -> TDD -> verify -> review. No UI code before a failing test.
- Read DESIGN.md / design tokens first. Reuse components in components/ui (check Storybook MCP) before creating new ones.
- Tokens only; no raw colors or px values.
- Tests: behavior + a11y (role queries, axe), cover loading/empty/error/disabled states.
- After each UI change: screenshot at mobile and desktop via Playwright MCP, fix visual issues, then run design critique/audit.
- Do not claim done until tests, lint, typecheck and build output has been read.
```

## 6. Chưa xác minh / việc nên làm

- Thảo luận Reddit và X: chưa lấy được (Reddit lỗi kênh). Có thể chạy `agent-reach update` hoặc `agent-reach add reddit` nếu bạn đồng ý, sau đó tìm lại.
- Các skill trong superpowers-extensions chưa được đọc mã; cần review `SKILL.md` trước khi cài.
- Chưa đọc chương "Visual TDD" của Storybook Visual Testing Handbook: [link](https://storybook.js.org/tutorials/visual-testing-handbook/react/en/workflow/).
- Nên thử một component thật trên nhánh riêng, đo số vòng sửa thị giác trước và sau khi thêm Playwright loop.

## Nguồn

- [The Eyes Have It: Closing the Agentic Design Loop (DEV)](https://dev.to/ashmortar/the-eyes-have-it-closing-the-agentic-design-loop-3819)
- [Test-Driven Development with AI (Builder.io)](https://www.builder.io/blog/test-driven-development-ai)
- [superpowers-extensions (GitHub)](https://github.com/MarcelRoozekrans/superpowers-extensions)
- [obra/superpowers (GitHub)](https://github.com/obra/superpowers)
- [Storybook AI / MCP](https://storybook.js.org/ai)
- [Storybook MCP component libraries (LogRocket)](https://blog.logrocket.com/storybook-mcp-component-libraries/)
- [Fluent UI visual-test skill](https://raw.githubusercontent.com/microsoft/fluentui/master/.agents/skills/visual-test/SKILL.md)
- [TDDev (arXiv)](https://arxiv.org/html/2605.17242v1)
- [Visual regression testing AI-generated UIs (Augment)](https://www.augmentcode.com/guides/visual-regression-testing-ai-generated-uis)
- [Best Claude Code Skills: An Honest 2026 Roundup (SuperDesign)](https://superdesign.dev/blog/best-claude-code-skills)
- [Claude-Code-Frontend-Design-Toolkit (Brightcoding)](https://www.blog.brightcoding.dev/2026/11/23/wilwaldonclaude-code-frontend-design-toolkit-70-skills-for-better-ai-ui)
- [Visual Testing Handbook: workflow (Storybook)](https://storybook.js.org/tutorials/visual-testing-handbook/react/en/workflow/)
