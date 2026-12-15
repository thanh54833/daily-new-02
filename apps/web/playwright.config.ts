import { defineConfig } from '@playwright/test'

export default defineConfig({
  testDir: 'e2e',
  timeout: 60_000,
  use: { baseURL: 'http://127.0.0.1:5173' },
  webServer: [
    {
      command: 'node e2e/fixture-server.mjs',
      port: 5099,
      reuseExistingServer: false,
    },
    {
      command:
        'rm -f /tmp/daily-e2e.db && dotnet run --project ../api/src/Daily.Api/Daily.Api.csproj --urls http://127.0.0.1:5080',
      port: 5080,
      timeout: 120_000,
      reuseExistingServer: false,
      env: {
        OPENCODE_DATA_URL: 'http://127.0.0.1:5099/index.json',
        SQLITE_PATH: '/tmp/daily-e2e.db',
        CORS_ORIGIN: 'http://127.0.0.1:5173',
      },
    },
    {
      command: 'npm run dev -- --host 127.0.0.1 --port 5173',
      port: 5173,
      reuseExistingServer: false,
      env: { VITE_API_BASE_URL: 'http://127.0.0.1:5080' },
    },
  ],
})
