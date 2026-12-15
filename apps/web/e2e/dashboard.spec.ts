import { expect, test } from '@playwright/test'

test('thu thập trang chủ OpenCode và đổi sang tuần', async ({ page }) => {
  await page.goto('/')
  await expect(
    page.getByText('Chưa có dữ liệu. Bấm Thu thập để lấy metric OpenCode.'),
  ).toBeVisible()
  await page.getByRole('button', { name: 'Thu thập' }).click()
  await expect(
    page
      .getByRole('region', { name: 'Bảng xếp hạng' })
      .getByRole('cell', { name: 'DeepSeek V4.1 Flash' }),
  ).toBeVisible()
  const tokens = page.getByRole('region', { name: 'Token theo model' })
  await expect(tokens.getByRole('cell', { name: '1.0T' }).first()).toBeVisible()
  await tokens.getByRole('button', { name: 'Tuần' }).click()
  await expect(tokens.getByRole('cell', { name: '2.0M' }).first()).toBeVisible()
  await expect(tokens.locator('svg.recharts-surface').first()).toBeVisible()
})
