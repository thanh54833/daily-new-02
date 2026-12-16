# .NET Best Practices 2026

> Ngày tổng hợp: 2026-12-16
> Độ tin cậy: kết quả search chủ yếu là blog cộng đồng và bài LinkedIn. Chỉ có bài announce của Microsoft là nguồn chính thức. Các mục đánh dấu **(kiến thức nền)** không được xác nhận trực tiếp từ kết quả search; hãy đối chiếu Microsoft Learn trước khi áp dụng.

## 1. Phiên bản và hỗ trợ

| Mục | Ghi chú |
|---|---|
| .NET 10 | Bản **LTS**, phát hành 11/2025, hỗ trợ 3 năm đến 10/11/2028 (theo thông báo Microsoft) |
| C# 14 | Đi kèm SDK .NET 10 |
| Khuyến nghị | Dự án production nên nâng lên .NET 10; nâng dependency cùng framework |

Một bài DEV ghi C# 14 "GA 11/2026" là sai (mâu thuẫn với thông báo chính thức), đã bỏ qua.

## 2. C# 14 (điểm thường được nhắc)

- Keyword `field` trong property: bỏ boilerplate backing field.
- Toán tử gán null-conditional `?.=`.
- Extension properties/members.
- Bật `<Nullable>enable</Nullable>` và `TreatWarningsAsErrors` cho dự án mới.
- Ưu tiên `record`, `required`, primary constructor, collection expressions, pattern matching.

## 3. ASP.NET Core 10

- **Minimal APIs** là hướng chính cho API mới; dùng route groups, filter, binding rõ ràng. MVC vẫn hợp lệ cho dự án lớn đã có.
- **ProblemDetails** (RFC 9457) cho lỗi thống nhất; dùng `IExceptionHandler`.
- **OpenAPI** tích hợp sẵn (`Microsoft.AspNetCore.OpenApi`) thay cho Swashbuckle ở dự án mới (kiến thức nền).
- **OpenTelemetry**: tích hợp dễ hơn ở bản 10; xuất traces/metrics/logs qua OTLP.
- **Identity**: hỗ trợ passkeys.
- **HybridCache** (L1 in-memory + L2 phân tán, chống cache stampede) cho dữ liệu đọc nhiều. Phần này không được xác nhận trong search, kiểm tra trang "What's new in ASP.NET Core 10".
- Framework tự trả bộ nhớ pool không dùng trong app chạy lâu.
- Blazor: nhiều cải tiến ở bản 10; chọn render mode theo nhu cầu (static SSR mặc định, interactive khi cần).

## 4. Kiến trúc

- Dự án nhỏ/vừa: **Vertical Slice** (nhóm theo feature, mỗi slice tự chứa handler, validator, endpoint).
- Dự án phức tạp: kết hợp **Clean Architecture** bên trong từng feature slice.
- Đánh đổi: slice linh hoạt nhưng dễ trùng lặp và thiếu nhất quán; cần quy ước thư mục và code review rõ.
- Modular monolith trước, microservices khi có lý do rõ ràng (kiến thức nền).
- Dùng DI có sẵn; đăng ký theo module (extension method); tránh service locator.
- Cẩn trọng với thư viện mediator/mapping có giấy phép thương mại; đánh giá license trước khi chọn (kiến thức nền).

## 5. Dữ liệu (EF Core 10)

- LINQ cải tiến, hiệu năng tốt hơn, hỗ trợ Cosmos DB tốt hơn.
- `AsNoTracking` cho truy vấn chỉ đọc; projection (`Select`) thay vì load cả entity.
- Tránh N+1 (`Include`/split query có chủ đích); dùng compiled query cho đường nóng.
- Migration chạy trong pipeline CI/CD, không chạy tự động khi app khởi động ở production.
- Dapper cho truy vấn thô cần tốc độ tối đa.

## 6. Hiệu năng

- `async/await` xuyên suốt, truyền `CancellationToken`; không dùng `.Result`/`.Wait()`.
- Giảm allocation: `Span<T>`, `ArrayPool`, `ValueTask` đúng chỗ, `System.Text.Json` source generators.
- Response caching/output caching, nén response, `HttpClientFactory` (tránh `new HttpClient()` mỗi request).
- Rate limiting middleware có sẵn; health checks cho readiness/liveness.
- Native AOT cho service nhỏ/khởi động nhanh (cần tương thích reflection); đo trước khi chọn (kiến thức nền, search không có kết quả).
- Đo bằng BenchmarkDotNet, dotnet-counters/trace trước khi tối ưu.

## 7. Cloud-native và quan sát

- **.NET Aspire** để orchestration dev local, service discovery, telemetry mặc định (kiến thức nền, không xác nhận từ search).
- OpenTelemetry + structured logging (`ILogger`, source-generated `LoggerMessage`); không log dữ liệu nhạy cảm.
- Container hóa bằng `dotnet publish /t:PublishContainer`, image chạy non-root (kiến thức nền).
- Cấu hình: `IOptions<T>` + validation (`ValidateOnStart`); secret qua Key Vault/User Secrets, không commit.

## 8. Bảo mật

- Authentication/authorization theo policy; JWT/OIDC chuẩn, passkeys cho Identity.
- Validate input ở biên (FluentValidation hoặc DataAnnotations/minimal API validation).
- HTTPS + HSTS, CORS chặt, anti-forgery cho form.
- Bật NuGet audit, Dependabot/Renovate; cập nhật patch bảo mật thường xuyên.
- Không dùng thư viện serialize nguy hiểm (BinaryFormatter đã bị gỡ).

## 9. Testing và chất lượng

- xUnit (hoặc TUnit/NUnit) + `WebApplicationFactory` cho integration test; Testcontainers cho DB thật.
- Analyzers (.NET analyzers, Roslynator), `.editorconfig`, `dotnet format` trong CI.
- Central Package Management (`Directory.Packages.props`) và `Directory.Build.props` cho solution nhiều project.

## 10. Checklist nhanh

- [ ] Target .NET 10 LTS, bật nullable, warnings as errors
- [ ] Minimal APIs + ProblemDetails + OpenAPI tích hợp
- [ ] Kiến trúc vertical slice (hoặc hybrid với Clean) có quy ước rõ
- [ ] EF Core: AsNoTracking, projection, tránh N+1
- [ ] Async + CancellationToken; HttpClientFactory
- [ ] HybridCache cho dữ liệu đọc nhiều
- [ ] OpenTelemetry, health checks, structured logging
- [ ] Secret ngoài code; NuGet audit bật
- [ ] Integration test với Testcontainers

## Nguồn

- [Announcing .NET 10 (Microsoft DevBlogs)](https://devblogs.microsoft.com/dotnet/announcing-dotnet-10/)
- [What's new in .NET 10 (Microsoft Learn)](https://learn.microsoft.com/en-in/dotnet/core/whats-new/dotnet-10/overview)
- [.NET 10 release (InfoQ)](https://www.infoq.com/news/2025/11/dotnet-10-release)
- [Microsoft announces .NET 10 LTS (SD Times)](https://sdtimes.com/msft/microsoft-announces-release-of-net-10-lts/)
- [.NET 10 tips (codewithmukesh)](https://codewithmukesh.com/blog/dotnet-10-tips/)
- [What's new in ASP.NET Core 10 (Telerik)](https://www.telerik.com/blogs/whats-new-net-10-aspnet-core)
- [10 ASP.NET Core 10 features for production (C# Corner)](https://www.c-sharpcorner.com/article/10-asp-net-core-10-features-that-actually-improve-production-applications/)
- [New features in .NET 10 and C# 14 (DEV)](https://dev.to/antonmartyniuk/new-features-in-net-10-and-c-14-2gb2)
- [Clean Architecture and Vertical Slices (DEV)](https://dev.to/antonmartyniuk/the-best-way-to-structure-your-net-projects-with-clean-architecture-and-vertical-slices-k7e)
- [Vertical Slice Architecture in ASP.NET Core (NDepend)](https://blog.ndepend.com/vertical-slice-architecture-in-asp-net-core/)
- [Maintainable .NET solution structure (DEV)](https://dev.to/mashrulhaque/how-to-design-a-maintainable-net-solution-structure-for-growing-teams-284n/comments)
