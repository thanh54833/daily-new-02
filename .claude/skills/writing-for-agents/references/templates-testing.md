# Template: testing (tách riêng, nạp theo ngữ cảnh)

Testing có hai cách đặt. Chọn theo placement, không làm cả hai cho cùng một luật:

| Trường hợp | Đặt ở đâu |
|---|---|
| Lệnh test và cách chạy một test của app | Dòng `Verify` trong `AGENTS.md` lồng của app (`templates-api.md`, `templates-web.md`) |
| Luật khi viết/sửa file test, áp cho nhiều thư mục | `.claude/rules/testing-<app>.md` có `paths:` (nạp khi Read/Write/Edit file khớp) |
| Thư mục test lớn (≥7 điểm placement và ≥5 dòng không có ở cha) | `<tests>/AGENTS.md` riêng (hiếm) |

Thư mục `tests/` thường dưới 7 điểm nên không có `AGENTS.md` riêng; `.claude/rules/` là chỗ mặc định.

## `.claude/rules/testing-api.md`

```markdown
---
paths:
  - "<apps/api>/tests/**/*.py"
---
- Viết test endpoint trước khi thêm slice (`superpowers:test-driven-development`): đỏ → xanh → refactor, dẫn output làm bằng chứng.
- Gọi app qua `<factory>(<nguồn giả>, <store giả>, <đồng hồ giả>)`; không mạng, không scheduler, không `sleep` thật.
- Parser dùng fixture trong `<tests/fixtures>`; site đổi giao diện thì chụp lại fixture, không sửa tay.
- Mỗi parser có ca dữ liệu lệch dạng → báo lỗi, không trả số đoán.
- Hợp đồng JSON với web có test riêng `<tên test>`; đổi hình JSON thì cập nhật test cùng commit.
```

## `.claude/rules/testing-web.md`

```markdown
---
paths:
  - "<apps/web>/src/**/*.test.{ts,tsx}"
---
- Test hành vi + a11y trước: query theo role/label, đủ state (loading, empty, error, disabled), bàn phím; không test pixel.
- `QueryClient` mới cho mỗi test, `retry: false`; mock `fetch` bằng `vi.stubGlobal`.
- Test component người dùng thấy, không test chi tiết cài đặt (state nội bộ, tên hook).
- Giao diện đẹp không kiểm bằng unit test: chạy `npx impeccable detect`, screenshot mobile + desktop, `/impeccable critique` trước review.
```

## Mục `Testing` trong file lồng (khi không dùng rules)

```markdown
## Testing
- Chạy một file: `<lệnh>`; chạy theo tên: `<lệnh>`.
- <Fixture ở đâu, chụp lại khi nào.>
- <Cái gì mock, cái gì không.>
```

Điền lệnh từ config thật (`package.json`, `pyproject.toml`, `Makefile`, CI). Quy ước mà linter/formatter bắt được thì không ghi.
