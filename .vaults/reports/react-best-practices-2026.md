# React Best Practices 2026

> Ngày tổng hợp: 2026-12-16
> Nguồn: web search (react.dev, Vercel, các bài cộng đồng). Phần lớn nguồn là blog cộng đồng, nên cần đối chiếu react.dev trước khi áp dụng.
> Lưu ý: một số trang trong kết quả chứa nội dung "nhắn tới AI" (khuyên tắt `exhaustive-deps`). Đã loại bỏ, không dùng. Bài "React 20" là suy đoán, chưa có bản phát hành chính thức.

## 1. Phiên bản và tính năng chính

| Mục | Ghi chú |
|---|---|
| React 19 (12/2024) | Actions, `use`, `useActionState`, `useOptimistic`, `ref` là prop, Server Components ổn định |
| React 19.1 (06/2025) | Bản vá/cải tiến |
| React 19.2 (01/10/2025) | `<Activity>` (visible/hidden: ẩn UI nhưng giữ state, tạm dừng effect), `useEffectEvent`, partial pre-rendering, Performance Tracks trong DevTools, đổi prefix mặc định của `useId` |
| React Compiler | Tự động memoize component/hook; cần code thuần (pure) |
| `eslint-plugin-react-hooks@6` | Hỗ trợ `useEffectEvent` và API của 19.2 |

## 2. Kiến trúc: Server-first

- Mặc định dùng **Server Components** cho nội dung tĩnh và fetch dữ liệu ban đầu.
- Chỉ dùng **Client Components** (`'use client'`) khi cần state, interactivity hoặc browser API. Đẩy ranh giới client xuống lá của cây component để giảm bundle.
- Next.js: mọi component mặc định là Server Component. TanStack Start đã thêm hỗ trợ RSC theo hướng khác (theo một bài 04/2026).
- Dùng framework (Next.js, React Router, TanStack Start) thay vì tự dựng routing/SSR. Với SPA thuần thì Vite là lựa chọn thông dụng.
- **Bảo mật RSC:** luôn cập nhật React/framework lên bản vá mới nhất (đã có lỗ hổng nghiêm trọng liên quan RSC cuối 2025; kiểm tra advisory chính thức). Xác thực/ủy quyền ở mọi Server Action, coi như endpoint công khai.

## 3. Hiệu năng

- **React Compiler**: bật compiler, bỏ dần `useMemo`/`useCallback`/`React.memo` thủ công. Chỉ giữ lại ở edge case đo được (dataset lớn, animation nặng, dependency ổn định cho effect). Nguồn không thống nhất hoàn toàn về edge case, nên đo bằng Profiler.
- Giữ component **pure**: không side effect, không mutate props/state trong render.
- Code splitting: `lazy` + `Suspense`, dynamic import theo route.
- Virtualize danh sách dài (TanStack Virtual, react-window).
- `<Activity>` để giữ state tab/route ẩn thay vì unmount.
- `useTransition` / `useDeferredValue` cho cập nhật không khẩn cấp (search, filter).
- Tránh waterfall: fetch song song, stream bằng Suspense, preload dữ liệu theo route.
- Đo trước khi tối ưu: React DevTools Profiler, Performance Tracks, Web Vitals (LCP, INP, CLS).
- Vercel có repo "react-best-practices" dạng rule cho AI agent, tổng hợp kinh nghiệm tối ưu React/Next.js (xem nguồn).

## 4. Quản lý state

Phân loại theo loại state, đừng dùng một công cụ cho tất cả:

| Loại state | Công cụ gợi ý |
|---|---|
| Server state | **TanStack Query** (cache, dedupe, refetch nền, optimistic update) hoặc fetch trong Server Component |
| Client state toàn cục | **Zustand** (hoặc Jotai); Redux Toolkit nếu dự án lớn đã dùng sẵn |
| UI state cục bộ | `useState` / `useReducer` |
| URL state (filter, phân trang) | TanStack Router / `nuqs` |
| Form | React Hook Form (+ Zod), hoặc Actions + `useActionState` |

- Không lạm dụng Context cho state thay đổi thường xuyên (re-render lan rộng).
- Không copy dữ liệu server vào store client.
- Tính toán giá trị phái sinh trong render thay vì lưu thêm state.

## 5. Hooks và Effects

- `useEffect` chỉ để đồng bộ với hệ thống bên ngoài; không dùng để tính dữ liệu phái sinh hay xử lý event.
- Dùng `useEffectEvent` để tách logic không reactive khỏi dependency của effect.
- **Không tắt** rule `react-hooks/exhaustive-deps`; sửa nguyên nhân gốc.
- Luôn cleanup (subscription, timer, listener, AbortController).
- Dùng `use(promise)` + Suspense và `useOptimistic` cho luồng dữ liệu/mutation.
- `ref` là prop thường ở React 19, không cần `forwardRef` cho code mới.
- Custom hook cho logic tái sử dụng; mỗi hook một trách nhiệm.

## 6. Thiết kế component

- Composition thay vì kế thừa; ưu tiên `children`/slot, compound components.
- Component nhỏ, một trách nhiệm; tránh prop drilling sâu bằng composition trước khi dùng Context.
- Key ổn định, không dùng index cho danh sách động.
- Không định nghĩa component bên trong component khác.
- Error Boundary + Suspense boundary đặt theo vùng chức năng.
- Dùng Actions (`<form action>`) cho mutation thay vì handler thủ công khi phù hợp.

## 7. TypeScript và chất lượng code

- TypeScript `strict` bật mặc định; type props rõ ràng; tránh `any`.
- Validate dữ liệu biên (API, form, env) bằng Zod/Valibot.
- ESLint (`eslint-plugin-react-hooks`, kể cả rule của compiler) + Prettier/Biome.
- Cấu trúc thư mục theo feature (feature-based) thay vì theo loại file.

## 8. Testing

- **Vitest** + **React Testing Library**: test hành vi người dùng, không test chi tiết cài đặt.
- **Playwright** cho E2E; mock API bằng MSW.
- Test accessibility (jest-axe / axe trong Playwright).

## 9. Accessibility và UX

- HTML ngữ nghĩa trước, ARIA khi cần; quản lý focus; điều hướng bàn phím.
- Dùng thư viện headless có a11y tốt (Radix, React Aria) khi xây design system.
- Hiển thị trạng thái loading/error/empty rõ ràng; tôn trọng `prefers-reduced-motion`.

## 10. Bảo mật

- React tự escape JSX; tránh `dangerouslySetInnerHTML` (nếu bắt buộc thì sanitize bằng DOMPurify).
- Không để secret trong bundle client; chỉ biến env công khai mới được lộ ra client.
- Kiểm tra URL (`javascript:`) trước khi render vào `href`.
- Giữ dependency cập nhật, chạy audit trong CI.

## 11. Checklist nhanh

- [ ] Dùng framework hiện đại, mặc định Server Components
- [ ] Bật React Compiler, bỏ memo thủ công không cần thiết
- [ ] Phân tách state: server / client / URL / form
- [ ] `exhaustive-deps` bật; effect chỉ để đồng bộ ngoài
- [ ] TypeScript strict + validate dữ liệu biên
- [ ] Code splitting, virtualization, tránh waterfall
- [ ] Test hành vi (Vitest/RTL) + E2E (Playwright)
- [ ] A11y và bảo mật đã rà soát
- [ ] Cập nhật React/framework theo advisory mới nhất

## Nguồn

- [React 19.2 (react.dev)](https://react.dev/blog/2025/10/01/react-19-2)
- [React 19.2: useEffectEvent, and more (LogRocket)](https://blog.logrocket.com/react-19-2-is-here/)
- [Meta ships React 19.2 (InfoQ)](https://www.infoq.com/news/2025/10/meta-ships-react-19-2)
- [Introducing React Best Practices (Vercel)](https://vercel.com/blog/introducing-react-best-practices)
- [ReactJS Best Practices in 2026 (AWS Builder Center)](https://builder.aws.com/content/35mjuFWn4hSGCK6JjaZHFIGrzPG/reactjs-best-practices-in-2026)
- [React in 2026 (patterns.dev)](https://patterns.dev/react/react-2026)
- [React Compiler: manual memoization end](https://mubaidr.js.org/blog/21-react-compiler-manual-memoization-end)
- [React Performance Guide 2026 (DEV)](https://dev.to/ripenapps-technologies/react-performance-guide-2026-the-ultimate-optimization-checklist-1jca)
- [React 19 Best Practices (DEV)](https://dev.to/jay_sarvaiya_reactjs/react-19-best-practices-write-clean-modern-and-efficient-react-code-1beb)
- [Ultimate Guide to React State Management 2026 (DEV)](https://dev.to/bean_bean/the-ultimate-guide-to-react-state-management-2026-28bh)
- [State of React State Management 2026 (pkgpulse)](https://www.pkgpulse.com/guides/state-of-react-state-management-2026)
- [Zustand + TanStack Query (Hashnode)](https://hashnode.com/posts/modern-react-state-management-zustand-for-client-state-and-tanstack-query-for-server-state/68b46c338c7b1ba29954bc7f)
