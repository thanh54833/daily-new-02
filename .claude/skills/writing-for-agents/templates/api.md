# Template: `AGENTS.md` của app backend/API

Dùng cho thư mục là ranh giới module (`pyproject.toml`, `go.mod`, `*.csproj`, `package.json` backend) và qua delta test. Backend không nhận luật design. File ≤80 dòng.

```markdown
# <tên app API>

<Một câu: API làm gì + framework + runtime/pin version; nơi chứa spec hành vi nếu có (`docs/superpowers/specs/...`).>

- Verify (chạy trong `<cwd>`): `<lint>`, `<format check>`, `<test>`. <Cờ làm test nghiêm, vd cảnh báo thành lỗi.>
- Chạy: `<lệnh>` (cổng); tài liệu OpenAPI ở `<url>`. Thêm dependency bằng `<lệnh>`.
- Cấu trúc: `<core>` = <vai trò>; `<adapter/nguồn>` = <vai trò>; `<errors>` = <định dạng lỗi chuẩn>.
- Thêm một <endpoint | nguồn | handler> mới: <interface cần cài>, đăng ký ở `<file>`, thêm phía web `<file>` nếu hiển thị.
- Dependency được inject để test chèn bản giả: `<factory>(<tham số giả>)`; test không dùng mạng, không scheduler.
- Lỗi trả `<định dạng lỗi>`; không lộ chi tiết nội bộ ở 500.

## Dữ liệu và secret
- <Nơi dữ liệu cục bộ tự tạo, gitignore>.
- Env: `<TÊN>` (<ý nghĩa, bắt buộc/tuỳ chọn>) — tên lấy từ `<file config>`.

## Boundaries
- Đổi hình JSON phải đổi cả `<file kiểu phía web>` và test hợp đồng `<tên test>`.
- <Không đoán dữ liệu khi parse hỏng: báo lỗi.>

## Gotchas
- <Từ bằng chứng: nguồn chưa kiểm chứng live, giới hạn quota, tính năng chưa có.>
```

Lệnh theo stack (đọc từ config của repo, không bịa):

| Stack | Verify thường thấy | Nơi đọc |
|---|---|---|
| Python/uv | `uv run ruff check`, `uv run ruff format --check`, `uv run pytest` | `pyproject.toml`, `Makefile`, CI |
| Node API | script `lint`, `test`, `build` | `package.json` |
| .NET | `dotnet build`, `dotnet test` | `*.csproj`, CI |
| Go | `go vet ./...`, `go test ./...` | `go.mod`, CI |
