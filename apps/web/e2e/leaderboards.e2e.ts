import { expect, test } from '@playwright/test'

test.beforeEach(async ({ request }) => {
  const res = await request.post('http://localhost:5081/api/leaderboards/e2e/refresh', {
    headers: { Authorization: 'Bearer e2e-token' }, // token cố định của tests/e2e_app.py
  })
  // 429 = đã seed trong cooldown của lần trước; dữ liệu vẫn còn trong DB bộ nhớ.
  expect([200, 429]).toContain(res.status())
})

test('trang leaderboard hiện thẻ từ nguồn giả', async ({ page }) => {
  await page.goto('/')
  await expect(page.getByRole('heading', { name: 'Bảng E2E' })).toBeVisible()
  await expect(page.getByText('Model A')).toBeVisible()
  await expect(page.getByText('Model B')).toBeVisible()
})

test('trang không ghi lỗi ra console', async ({ page }) => {
  const errors: string[] = []
  page.on('console', (m) => m.type() === 'error' && errors.push(m.text()))
  page.on('pageerror', (e) => errors.push(e.message))
  await page.goto('/')
  await expect(page.getByText('Model A')).toBeVisible()
  expect(errors).toEqual([])
})
