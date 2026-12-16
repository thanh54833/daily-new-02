import { defineConfig } from '@playwright/test'

export default defineConfig({
  testDir: 'e2e',
  testMatch: '**/*.e2e.ts',
  fullyParallel: false,
  workers: 1,
  retries: process.env.CI ? 1 : 0,
  reporter: process.env.CI ? [['github'], ['html', { open: 'never' }]] : 'list',
  use: { baseURL: 'http://localhost:5174', trace: 'retain-on-failure' },
  projects: [{ name: 'chromium', use: { browserName: 'chromium' } }],
  webServer: [
    {
      command: 'uv run uvicorn tests.e2e_app:app --port 5081',
      cwd: '../api',
      url: 'http://localhost:5081/api/leaderboards',
      reuseExistingServer: !process.env.CI,
    },
    {
      command: 'npm run dev -- --port 5174 --strictPort',
      env: { API_URL: 'http://localhost:5081' },
      url: 'http://localhost:5174',
      reuseExistingServer: !process.env.CI,
    },
  ],
})
