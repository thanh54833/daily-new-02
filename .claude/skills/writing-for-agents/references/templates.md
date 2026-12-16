# Templates

Điền từ bằng chứng của repo; xóa dòng không áp dụng. Không để placeholder trong file cuối.

## Root `AGENTS.md`

```markdown
# <repo name>

<Một câu: repo làm gì + stack chính.>

## Map
| Path | Chứa gì |
|---|---|
| `apps/web` | <app FE; xem apps/web/AGENTS.md> |
| `packages/ui` | <component dùng chung; xem packages/ui/AGENTS.md> |
| `packages/tokens` | <nguồn token; xem packages/tokens/AGENTS.md> |

## Commands
- Dev/build: `<lệnh từ package.json>`
- Verify trước khi báo xong: `<lint>`, `<typecheck>`, `<test>` (khớp CI `.github/workflows/<file>`)
- Design check: `npx impeccable detect <src dir>`

## Design (FE, khi có file Impeccable)
- Trước mọi thay đổi UI, đọc `PRODUCT.md` (người dùng, ràng buộc) và `DESIGN.md` (token, luật).
- Trước khi sửa một trang, đọc `.impeccable/surfaces/<route>.md`; trang chưa có brief thì tạo brief trước (`/impeccable shape`).
- Sau thay đổi token hoặc thị giác đã duyệt, chạy `/impeccable document`.

## UI task order (khi team dùng Superpowers)
brainstorming (surface brief) → writing-plans (component dùng lại, token, đủ state) → test-driven-development (hành vi + a11y trước) → `npx impeccable detect` + screenshot mobile/desktop + `/impeccable critique` → verification-before-completion (lệnh ở Commands).

## Conventions
- <Quy ước không suy ra được từ code/config, viết dạng việc cần làm, có điều kiện kiểm.>

## Gotchas
- <Bằng chứng từ repo: script trỏ file thiếu, config rỗng, placeholder, port cố định.>
```

## `packages/ui/AGENTS.md` (design system, tái dùng component)

```markdown
# @<scope>/ui

Luật thiết kế nằm ở `DESIGN.md`; file này chỉ nói cách enforce.

## Trước khi tạo component
- Tìm trong `src/components/` và Storybook; có bản gần giống thì thêm variant.
- Cùng một mẫu xuất hiện từ 3 nơi → `/impeccable extract`, rồi chuyển các nơi cũ sang bản mới và xóa bản trùng.

## Thêm component
- File trong `src/components/`, test cạnh bên (`*.test.tsx`), story, export ở `src/index.ts`.
- Variant bằng `cva`; chỉ dùng class ánh xạ tới token.
- Test hành vi + a11y trước: query theo role/label, đủ state, bàn phím.

## Done khi
- `<test cmd>` xanh, `npx impeccable detect packages/ui` sạch.
```

## `packages/tokens/AGENTS.md`

```markdown
# @<scope>/tokens

- `tokens.json` (<định dạng, vd DTCG>) là nguồn; không sửa file sinh ra.
- Đặt tên theo vai trò (`color.action.primary`), không theo giá trị.
- Đổi token → chạy `/impeccable document` để làm mới `DESIGN.md`, rồi chạy `npx impeccable detect`.
- <Gotcha từ bằng chứng, vd script `build` trỏ file chưa có.>
```

## `apps/<web>/AGENTS.md`

```markdown
# <web app>

- Route group `(app)` = <vai trò>, `(marketing)` = <vai trò>.
- Mỗi trang đọc brief của nó ở `.impeccable/surfaces/<route>.md` và theo mode ghi trong đó.
- Dựng UI từ `@<scope>/ui`; thiếu primitive thì thêm vào `packages/ui`.
- Gọi API qua `src/lib/api.ts`.
- Kiểm tra: `<test cmd>`, `<e2e cmd>`; screenshot mobile rồi desktop.
```

## `.claude/rules/ui.md` (luật áp nhiều thư mục)

```markdown
---
paths:
  - "packages/ui/**/*.{ts,tsx}"
  - "apps/**/src/**/*.tsx"
---
- Màu, spacing, radius, font lấy từ token trong `DESIGN.md`.
- Dùng component từ `@<scope>/ui` trước khi viết mới.
- Sau khi sửa: `npx impeccable detect <đường dẫn>`.
```

## `CLAUDE.md` shim (chỉ khi repo đã có CLAUDE.md)

```markdown
@AGENTS.md
```

Thêm vào đầu file CLAUDE.md sẵn có (qua diff cho user duyệt); giữ nguyên phần còn lại.
