# Template: `AGENTS.md` của app FE và package design system

Dùng cho app FE (deps FE hoặc nhiều file `.tsx/.vue/...`) và package vai trò design system (`ui`, `tokens`, `theme`). Luật thiết kế ở `DESIGN.md`, file này chỉ nói cách làm và cách enforce. File ≤80 dòng.

## `apps/<web>/AGENTS.md`

```markdown
# <web app>

<Một câu: framework + công cụ build/test + pin runtime.>

- Cấu trúc theo feature: `src/features/<feature>/` chứa component, hook, test cạnh nhau; dùng chung ở `src/lib/`.
- Gọi API qua `<src/lib/api.ts>`; mỗi truy vấn là một hook `use<Name>`; <thư viện server-state>; không copy dữ liệu server vào store client.
- <Quy ước framework không suy ra được, vd React Compiler bật → không `useMemo` thủ công; `useEffect` chỉ để đồng bộ hệ ngoài.>
- Token và class dùng chung ở `<đường dẫn css/tokens>`; dùng biến/class có sẵn thay vì màu/font mới.
- Mỗi trang đọc brief ở `.impeccable/surfaces/<route>.md` và theo mode ghi trong đó; thiếu primitive thì thêm vào `<packages/ui>`.
- Env công khai: tiền tố `<VITE_>`, khai báo ở `<.env.example>`.
- Verify: `<lint>`, `<test>`, `<build>`, `<design:check>`, rồi screenshot mobile và desktop.

## Gotchas
- <Từ bằng chứng: không có script typecheck riêng → build chạy tsc; font tự host ở `<đường dẫn>`>.
```

## `packages/ui/AGENTS.md`

```markdown
# @<scope>/ui

Luật thiết kế ở `DESIGN.md`; file này chỉ nói cách enforce.

## Trước khi tạo component
- Tìm trong `src/components/` và Storybook; có bản gần giống thì thêm variant.
- Cùng một mẫu xuất hiện từ 3 nơi → `/impeccable extract`, chuyển các nơi cũ sang bản mới, xóa bản trùng.

## Thêm component
- File ở `src/components/`, test cạnh bên, story, export ở `src/index.ts`; variant bằng `cva`; chỉ class ánh xạ tới token.
- Story và test phủ đủ state áp dụng được (loading, empty, error, disabled) và thao tác bàn phím.

## Done khi
- `<test cmd>` xanh và `npx impeccable detect packages/ui` sạch.
```

## `packages/tokens/AGENTS.md`

```markdown
# @<scope>/tokens

- `<tokens.json>` (<định dạng>) là nguồn; không sửa file sinh ra.
- Đặt tên theo vai trò (`color.action.primary`), không theo giá trị.
- Thêm token: thêm vào nguồn rồi build lại; component chỉ dùng token, không giá trị thô.
- Đổi token → `/impeccable document` làm mới `DESIGN.md`, rồi `npx impeccable detect`.
- <Gotcha từ bằng chứng, vd script `build` trỏ file chưa có.>
```
