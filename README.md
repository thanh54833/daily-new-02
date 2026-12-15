# daily-new

Dashboard thu metric trang chủ [OpenCode Data](https://opencode.ai/data/) và xem lại. Mỗi lần bấm **Thu thập** lưu một snapshot SQLite. Nguồn khác sẽ thêm bằng adapter sau.

## Chạy local

Từ thư mục gốc repo:

```bash
make dev
```

API ở http://127.0.0.1:5080, web ở http://127.0.0.1:5173. Ctrl+C tắt cả hai. Bấm **Thu thập** trên web. File SQLite mặc định là `apps/api/data/daily.db`. Biến môi trường nằm trong `.env.example`.

Đẩy branch hiện tại lên `origin`:

```bash
make pc
```

## Kiểm chứng

```bash
dotnet test apps/api/tests/Daily.Api.Tests /p:CollectCoverage=true
cd apps/web
npm run lint
npm run format
npm run typecheck
npm test
npx playwright install chromium
npm run e2e
```
