# daily-new

Monorepo: .NET 10 Minimal API (`apps/api`) + React 19/Vite SPA (`apps/web`), đang ở trạng thái template trống, feature thêm dần.

## Map
| Path | Chứa gì |
|---|---|
| `apps/api` | API .NET theo vertical slice (`src/Api/Features/<Feature>`), test ở `apps/api/tests/Api.Tests` |
| `apps/web` | SPA React theo feature (`src/features/<feature>`); xem `apps/web/AGENTS.md` |
| `PRODUCT.md` | Impeccable: người dùng, mục đích, ràng buộc sản phẩm |
| `DESIGN.md` | Impeccable: token màu/typography và luật thiết kế |
| `.vaults/reports` | Báo cáo best practice (.NET, React, Superpowers) làm cơ sở cho quy ước ở đây |
| `Makefile` | `make pc` = `git add -A` + commit + push |

## Commands
- API: `dotnet run --project src/Api` (cổng 5080), verify bằng `dotnet test`; chạy trong `apps/api`.
- Web: `npm run dev` (cổng 5173, proxy tới API ở cổng 5080); verify bằng `npm run lint`, `npm test`, `npm run build`; chạy trong `apps/web`.
- Báo xong chỉ khi các lệnh verify của app đã sửa chạy xanh và đã đọc output.
- Design check: `npx impeccable detect apps/web/src`.

## Design
- Trước mọi thay đổi UI, đọc `PRODUCT.md` và `DESIGN.md`.
- Sau khi đổi token hoặc thị giác đã duyệt, chạy `/impeccable document`.

## Feature workflow (Superpowers)
brainstorming → writing-plans → test-driven-development → verification-before-completion → requesting-code-review. Spec lưu ở `docs/superpowers/specs/`, plan ở `docs/superpowers/plans/`.
- UI: brainstorming nêu mode và state (loading/empty/error/disabled); plan nêu component dùng lại và token; test hành vi + a11y trước; trước review chạy design check, screenshot mobile + desktop, `/impeccable critique`.
- API: viết test `WebApplicationFactory` cho endpoint trước, rồi mới thêm slice.

## Conventions
- API: mỗi feature một thư mục có `<Feature>Endpoints.cs` với `Map<Feature>Endpoints()`, đăng ký trong `Program.cs` dưới route group `api`.
- API: version package chỉ khai báo trong `apps/api/Directory.Packages.props`; warnings là lỗi, nên sửa cảnh báo thay vì tắt analyzer.
- API: truyền `CancellationToken`, lỗi trả ProblemDetails qua `GlobalExceptionHandler`.
- Secret ở user-secrets hoặc biến môi trường, không commit.

## Gotchas
- Máy dev có thể chỉ có runtime .NET mới hơn; `Directory.Build.props` đặt `RollForward=LatestMajor` để `net10.0` chạy được, prod vẫn dùng runtime 10.
- `apps/api/nuget.config` chỉ dùng nuget.org vì central package management báo NU1507 khi có nhiều nguồn mà chưa map; thêm nguồn nội bộ thì kèm package source mapping.
- `Microsoft.OpenApi` bị ghim ở `Directory.Packages.props` để vá GHSA-v5pm-xwqc-g5wc; giữ ghim đến khi bản kéo theo của ASP.NET đã vá.
- Chưa có CI (`.github` rỗng) và chưa có `.impeccable/surfaces/`; trang mới cần brief trước khi code (`/impeccable shape`).
