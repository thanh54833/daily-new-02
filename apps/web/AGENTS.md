# apps/web

- Cấu trúc theo feature: `src/features/<feature>/` chứa component, hook và test cạnh nhau; dùng chung ở `src/lib/`.
- Node ghim ở `.nvmrc`. Dev server proxy các request API tới `API_URL` (mặc định cổng 5080, cấu hình ở `vite.config.ts`).
- Gọi API qua `src/lib/api.ts` (`api<T>()`), mỗi truy vấn là một hook `use<Name>` dùng TanStack Query; không copy dữ liệu server vào store client.
- React Compiler bật trong `vite.config.ts`: viết component thuần, không `useMemo`/`useCallback` thủ công trừ khi Profiler chứng minh cần.
- `useEffect` chỉ để đồng bộ hệ ngoài; giữ rule `exhaustive-deps` bật và sửa nguyên nhân gốc.
- Test (Vitest + Testing Library, setup ở `src/test/setup.ts`): query theo role/label, mock `fetch` bằng `vi.stubGlobal`, `retry: false` cho `QueryClient` trong test.
- Token và component CSS của design system (`DESIGN.md`) nằm ở `src/index.css` dưới dạng biến `:root`; dùng biến/class có sẵn (`.btn-pad`, `.panel`, `.tb-cell`…) thay vì màu hoặc font mới. Font tự host ở `public/fonts/`.
- Env công khai dùng tiền tố `VITE_` và khai báo trong `.env.example`.
- Verify: `npm run lint`, `npm test`, `npm run build`, `npm run design:check`, rồi screenshot mobile và desktop.
- E2E: `npm run e2e` (Playwright, file `e2e/*.e2e.ts`) tự dựng API giả `apps/api/tests/e2e_app.py` ở cổng 5081 và web ở 5174, không đụng `make dev`; lần đầu cần `npx playwright install chromium`. Chỉ chạy trong CI (`playwright.yml`), không thuộc `make verify`.

## Gotchas
- `package.json` không có script typecheck riêng; `npm run build` chạy `tsc -b` nên dùng nó để bắt lỗi kiểu.
