# Skills UI/UX mạnh nhất 2026 cho Claude Code (design system + component reuse)

> Ngày tổng hợp: 2026-12-16
> Nguồn: WebSearch (listicle/blog) + GitHub search qua agent-reach (số sao/ngày push lấy trực tiếp từ GitHub API, tại thời điểm tổng hợp).
> Chưa cài hay chạy thử skill nào. Xếp hạng dưới đây là **đánh giá định hướng** dựa trên mô tả, mức độ phổ biến và các bài so sánh, không phải benchmark của mình.
> **Cảnh báo bảo mật:** một nguồn dẫn nghiên cứu cho thấy tỉ lệ đáng kể skill bên thứ ba có prompt injection. Luôn đọc `SKILL.md` và script đi kèm trước khi cài.

## 1. Bảng xếp hạng đề xuất

| # | Skill | Mạnh ở | Sao GitHub | Push gần nhất | Ghi chú |
|---|---|---|---|---|---|
| 1 | [anthropics/skills → `frontend-design`](https://github.com/anthropics/skills/tree/main/skills/frontend-design) | Baseline chính thức; thẩm mỹ editorial/tối giản, tránh "AI slop" | (repo chính thức) | - | Nên có đầu tiên; nhẹ, nhanh |
| 2 | [nextlevelbuilder/ui-ux-pro-max-skill](https://github.com/nextlevelbuilder/ui-ux-pro-max-skill) | **Design system**: CSDL tri thức thiết kế, sinh và lưu design system giữa các phiên | ~164k | 2026-12-15 | MIT. Chậm hơn và tốn token hơn frontend-design (một bài test: gần gấp đôi thời gian) |
| 3 | [Leonxlnx/taste-skill](https://github.com/Leonxlnx/taste-skill) | Art direction, ảnh tham chiếu, kiểm tra bằng trình duyệt; tham số điều chỉnh (variance, motion...) | ~130k | 2026-12-15 | MIT |
| 4 | [plugin87/ux-ui-agent-skills](https://github.com/plugin87/ux-ui-agent-skills) | **Tái sử dụng design system/token**: DTCG tokens, WCAG 2.2 AA→AAA, 26 skills, 52 gate làm fail build, đa framework, đồng bộ Figma | ~3.3k | 2026-11-18 | MIT. Gần nhất với yêu cầu "config chuẩn dev + tái sử dụng" |
| 5 | Impeccable (`pbakaus/impeccable`, gọi bằng `/impeccable`) | Quy trình thiết kế/chỉnh UI cho designer | (chưa kiểm tra repo gốc) | - | Có bản đóng gói lại: [JaimeJunr/claude-code-frontend-skills](https://github.com/JaimeJunr/claude-code-frontend-skills) gom frontend-design + Impeccable + UI UX Pro Max + Taste + Emil Kowalski |
| 6 | shadcn/ui skills, vd [Shadcnblocks-Skill](https://github.com/masonjames/Shadcnblocks-Skill), [creative-ui](https://github.com/krutikkkkkkkkk/creative-ui) | **Tái sử dụng component**: tri thức 2.500+ block/component shadcn, cài qua shadcn CLI | 39 / 37 | 2026-01 / 2026-11 | Sao thấp, cần review kỹ; thay bằng docs + MCP chính thức của shadcn nếu có |
| 7 | [Ormus-Solutions/LibreUIUX-Claude-Code](https://github.com/Ormus-Solutions/LibreUIUX-Claude-Code) | Bộ lớn: 74 skills, 93 agents (a11y, frontend workflow) | 132 | 2026-10-04 | Quá nhiều, dễ nặng context |
| 8 | Vercel React best-practices (100+ rule gồm a11y/UX audit) | Audit giao diện web và hiệu năng React | - | - | Bổ trợ cho review |

Bộ nhỏ theo ngữ cảnh: [rukkiecodes/claude-apple-design-system](https://github.com/rukkiecodes/claude-apple-design-system) (phong cách Apple), [Ludi-Herry/b-end-design-system-skill](https://github.com/Ludi-Herry/b-end-design-system-skill) (admin/B2B), [Ludi-Herry/mobile-design-system-skill](https://github.com/Ludi-Herry/mobile-design-system-skill) (iOS/Android).

Trong registry belt của bạn chỉ có kết nối MCP **figma** và **canva**; không có skill design nào đáng kể.

## 2. Combo khuyến nghị

**Tối thiểu, nhẹ:** `frontend-design` + `ui-ux-pro-max-skill`
**Cho dự án có design system thật, nhiều người dùng chung:** `frontend-design` + `plugin87/ux-ui-agent-skills` (token + gate) + shadcn/ui + Figma MCP
**Thêm gu thẩm mỹ khi làm landing/marketing:** thêm `taste-skill`

Không bật tất cả cùng lúc: nhiều skill chồng chéo (UI/UX Pro Max, Taste và Impeccable đều can thiệp phong cách) sẽ tốn context và cho kết quả mâu thuẫn. Chọn 1 skill "thẩm mỹ" chính.

## 3. Cấu hình chuẩn dev để tái sử dụng design system và component

Phần này là thực hành phổ biến (kiến thức nền), không phải từ kết quả search; áp dụng theo stack của bạn.

1. **Design tokens là nguồn sự thật**: lưu ở định dạng DTCG (JSON), sinh ra CSS variables / Tailwind theme. Không hard-code màu, spacing, font trong component.
2. **Component primitives**: dùng headless có a11y tốt (Radix / React Aria) + shadcn/ui làm nền; bọc thành component nội bộ trong một package/thư mục duy nhất (`components/ui`).
3. **Variants có kiểu**: `class-variance-authority` (cva) + `tailwind-merge`; mỗi component có API props nhất quán.
4. **Storybook** (hoặc tương đương) cho từng component, kèm test tương tác và kiểm tra a11y (axe).
5. **Visual regression** (Chromatic hoặc Playwright screenshots) để thay đổi token không phá UI.
6. **Monorepo** nếu nhiều app: `packages/ui` + `packages/tokens`, publish nội bộ.
7. **Lint/CI chặn vi phạm**: ESLint (cấm màu/pixel tùy ý, bắt buộc import từ `ui`), TypeScript strict, kiểm tra WCAG trong CI.
8. **Chỉ dẫn cho agent** trong `CLAUDE.md`/`AGENTS.md`:
   - luôn tái sử dụng component có sẵn trước khi viết mới;
   - chỉ dùng token, không giá trị thô;
   - mọi component mới phải có story + a11y check;
   - đường dẫn đến file token và thư mục `ui`.
9. **Figma MCP** (có sẵn trong belt) để kéo spec/token từ Figma thay vì đoán từ ảnh chụp.
10. Với `plugin87/ux-ui-agent-skills`: dùng các "gate" của họ làm bước CI; đây là điểm khác biệt so với các skill chỉ hướng dẫn bằng prompt.

## 4. Việc nên làm tiếp (chưa thực hiện)

- Cài thử `frontend-design` + một skill design-system trên một nhánh riêng, chạy cùng một brief và so sánh kết quả/token tiêu thụ.
- Đọc `SKILL.md` của từng skill trước khi cài.
- Kiểm tra repo gốc `pbakaus/impeccable` (chưa xác minh sao/giấy phép).

## Nguồn

- [Snyk: Top Claude skills for UI/UX engineers](https://snyk.io/articles/top-claude-skills-ui-ux-engineers/)
- [Builder.io: Claude skills for designers](https://www.builder.io/blog/claude-skills-for-designers)
- [Composio: 10 best design skills for Claude Code and Codex](https://composio.dev/blog/top-design-skills)
- [Best UI/UX Skills for Claude Code (2026) – claudeskills.info](https://claudeskills.info/best/ui-ux-skills/)
- [20 Best Claude Code Skills for UI/UX Design](https://pasqualepillitteri.it/en/news/576/claude-code-skills-design-uiux-guide)
- [UX Planet: Must-have UX/UI design skills for Claude Code](https://uxplanet.org/must-have-ux-ui-design-skills-for-claude-code-364e93e3a614)
- [UX Planet: I tested 3 Claude Code skills for web design](https://uxplanet.org/i-tested-3-claude-code-skills-for-web-design-which-one-is-best-521137220dc1)
- [agenticskills.io: best frontend skills](https://agenticskills.io/learn/best-frontend-skills)
- GitHub (qua agent-reach): các repo được liên kết trong bảng ở trên
