---
name: boilerplate-stack-explorer
description: >-
  Dùng khi cần khám phá bằng web search và chọn package/thư viện best practice
  cho từng hạng mục (cross-cutting concerns) của một ngôn ngữ/framework để build
  boilerplate production: theo số đông cộng đồng và các boilerplate chuẩn, ưu
  tiên mã nguồn mở miễn phí, chịu tải tốt.
---
# Playbook: Khám phá và chọn tech stack cho boilerplate production

Đầu vào: ngôn ngữ / framework (vd. ASP.NET Core, Node/NestJS, Go, Java/Spring, Python/FastAPI, React/Next.js), loại project (API, web, worker), phiên bản runtime mục tiêu, ràng buộc của công ty (DB, cloud, license).

Đầu ra: (1) bảng repo tham chiếu, (2) bảng hạng mục → package chọn + lý do + số liệu, (3) file khai báo dependency dùng được ngay (vd. Directory.Packages.props, package.json, go.mod, pom.xml, pyproject.toml), (4) danh sách tránh + caveat license, (5) chính sách bảo trì. Mọi số liệu đều có nguồn và ngày lấy; không bịa.

## Nguyên tắc chọn (theo thứ tự ưu tiên)
1. **License OSS thuần, dùng thương mại miễn phí**: MIT, Apache-2.0, BSD, ISC, MPL-2.0, PostgreSQL. Cẩn trọng: LGPL/GPL/AGPL (nghĩa vụ phân phối), dual-license, "Community Edition" có ngưỡng doanh thu, Source-Available (SSPL, BSL, Elastic, Sonar SAL), RPL. Kiểm tra license của **đúng phiên bản** định dùng, vì nhiều project đổi license ở major mới.
2. **Chính chủ / nền tảng trước**: tính năng built-in của framework hoặc package của vendor runtime (vd. Microsoft, Google, Spring team) thắng package bên thứ ba nếu đủ dùng.
3. **Số đông cộng đồng**: lượt tải gần đây (tuần/tháng, không chỉ tổng), số boilerplate chuẩn đang dùng, sao GitHub.
4. **Sức sống & bus-factor**: release gần nhất, commit gần nhất, số contributor thực, có tổ chức/công ty chống lưng, issue mở/đóng.
5. **Production-grade**: hiệu năng (benchmark độc lập, source-gen/AOT nếu có), bảo mật (CVE, advisory), tương thích phiên bản runtime LTS.
6. **Xu hướng**: nếu cộng đồng đang dịch chuyển (vd. sang lựa chọn mới vì đổi license), ghi rõ và ưu tiên lựa chọn đang lên nếu đã đủ trưởng thành.

## Bước 1: Chốt runtime và phạm vi
- Tra lịch hỗ trợ chính thức của runtime; chọn bản **LTS** đang được hỗ trợ dài nhất, ghi ngày hết hỗ trợ.
- Liệt kê hạng mục cần phủ (dùng tên chuẩn cross-cutting concerns): kiến trúc/cấu trúc solution, API/web framework, API docs (OpenAPI), data access/ORM + driver, migrations, CQRS/mediator (nếu là thói quen của hệ sinh thái), validation, mapping/serialization, authentication, authorization, logging, observability (traces/metrics/logs, OpenTelemetry), error handling (Problem Details RFC 9457 cho API), configuration/options + secrets, caching, resilience (retry/circuit breaker/timeout), rate limiting, CORS, security headers, health checks, API versioning, background jobs/scheduler, messaging (nếu cần), i18n, feature flags, testing (unit, mocking, assertion, integration với container, E2E, architecture tests), code quality (linter/analyzer/formatter), dependency management, container (Dockerfile), CI/CD, dependency/vulnerability scanning. Với web frontend thêm: state/server-state, routing, forms, a11y (WCAG), performance (Core Web Vitals), RUM, SEO, design tokens, consent.

## Bước 2: Tìm boilerplate/template tham chiếu
- Web search: "<framework> boilerplate <năm>", "<framework> clean architecture template", "<framework> starter kit production", "awesome-<framework>", template chính thức của vendor, sample app chính thức (vd. dotnet/eShop).
- Chọn 6–10 repo: gồm template chính thức, 2–3 template sao cao nhất, 2–3 repo mới cập nhật gần đây. Ghi sao, ngày push cuối, phiên bản runtime (đọc file cấu hình thật, không tin README).
- Đọc **file dependency thật** (raw GitHub): Directory.Packages.props/.csproj, package.json + lockfile, go.mod, pom.xml/build.gradle, pyproject.toml/requirements. Lập ma trận: package × repo.
- Bỏ repo archived hoặc không cập nhật > 18 tháng khỏi phần "xu hướng", chỉ dùng để thấy package cũ cần tránh.

## Bước 3: Lập danh sách ứng viên theo hạng mục
- Mỗi hạng mục 2–4 ứng viên: package xuất hiện nhiều nhất trong ma trận, lựa chọn built-in, và lựa chọn OSS thay thế cho package đã đổi license.
- Search thêm: "<package> alternative", "<package> license change", "<package> vs <package> <năm>", trang docs chính thức về tính năng built-in.

## Bước 4: Lấy số liệu thật cho từng ứng viên
- Registry: NuGet (azuresearch API / nugettrends), npm (api.npmjs.org/downloads, npmtrends), PyPI (pypistats), Maven Central, pkg.go.dev (importers), crates.io.
- GitHub API: stars, pushed_at, releases, contributors, open issues.
- License: trường license của registry + file LICENSE trong repo, cho đúng phiên bản; đọc FAQ/blog nếu có đổi license.
- Bảo mật: GitHub Advisory / OSV cho phiên bản chọn.
- Ghi ngày lấy số liệu; đánh dấu số nào chưa xác minh.

## Bước 5: Chấm và chọn
- Loại ngay ứng viên vi phạm Nguyên tắc 1.
- Với phần còn lại, chọn theo thứ tự: built-in đủ dùng → dùng nhiều nhất trong boilerplate chuẩn → tải gần đây cao → sức sống/bus-factor tốt.
- Ghi 1 lựa chọn chính + 1 thay thế, đánh dấu bắt buộc/tuỳ chọn, kèm lý do 1 dòng.
- Ghi rõ rủi ro (vd. một maintainer chính, bản ổn định cũ) và phương án dự phòng.

## Bước 6: Xuất kết quả
- Bảng repo tham chiếu (link, sao, runtime, ghi chú).
- Bảng hạng mục: hạng mục | tên chuẩn | package chọn | license | phiên bản | thay thế | bắt buộc/tuỳ chọn | lý do.
- File dependency trung tâm với phiên bản đã kiểm trên registry, pin các transitive cần thiết (bảo mật, xung đột).
- Cấu trúc thư mục gợi ý và nơi đặt từng concern.
- Danh sách tránh: package đổi license, deprecated, không còn bảo trì, kèm nguồn.
- Chính sách bảo trì: cập nhật patch hàng tháng (Dependabot/Renovate), review major theo quý, kiểm lại license mỗi lần nâng major, chạy scan lỗ hổng trong CI.

## Lưu ý chất lượng
- Không bịa số liệu, phiên bản, license; thiếu thì ghi "chưa xác minh".
- Kết quả web search có thể cũ: luôn kiểm phiên bản trên registry ngày hôm nay.
- Phân biệt tổng tải (installed base) với tải gần đây (xu hướng).
- Không nhầm cơ chế (middleware, pipeline behavior) với tên hạng mục.
- Ghi nguồn cho mọi khẳng định quan trọng.
