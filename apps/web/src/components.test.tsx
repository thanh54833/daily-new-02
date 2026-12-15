import '@testing-library/jest-dom/vitest'
import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it } from 'vitest'
import {
  CountryTable,
  Leaderboard,
  PeriodChart,
  StackChart,
} from './components.tsx'

describe('metric sections', () => {
  it('shows an empty chart and a missing series as zero', async () => {
    const { rerender } = render(<StackChart points={[]} />)
    expect(screen.getByText('Không có điểm.')).toBeTruthy()
    rerender(
      <StackChart
        points={[
          { date: '2026-12-14', total: '3', parts: { flash: '2', other: '1' } },
          { date: '2026-12-15', total: '2', parts: { flash: '2' } },
        ]}
      />,
    )
    const table = screen.getByRole('table')
    expect(within(table).getAllByText('0').length).toBeGreaterThan(0)
    expect(within(table).getByText('2026-12-15')).toBeTruthy()
  })

  it('switches day and week totals', async () => {
    const user = userEvent.setup()
    render(
      <PeriodChart
        label="Token theo model"
        daily={[
          {
            date: '2026-12-14',
            total: '1000000000000',
            parts: { flash: '1000000000000' },
          },
        ]}
        weekly={[
          { date: '2026-12-08', total: '2000000', parts: { flash: '2000000' } },
        ]}
      />,
    )
    const region = screen.getByRole('region', { name: 'Token theo model' })
    expect(within(region).getAllByText('1.0T').length).toBeGreaterThan(0)
    await user.click(within(region).getByRole('button', { name: 'Tuần' }))
    expect(within(region).getAllByText('2.0M').length).toBeGreaterThan(0)
    await user.click(within(region).getByRole('button', { name: 'Ngày' }))
    expect(within(region).getAllByText('1.0T').length).toBeGreaterThan(0)
  })

  it('leaves yesterday percent blank and sorts countries', async () => {
    const user = userEvent.setup()
    render(
      <>
        <Leaderboard
          pastWeek={[
            {
              rank: 1,
              model: 'm',
              name: 'DeepSeek V4.1 Flash',
              lab: 'deepseek',
              page: 'p',
              tokens: '1000000',
              changePercent: -13,
            },
          ]}
          pastDay={[
            {
              rank: 1,
              model: 'm',
              name: 'DeepSeek V4.1 Flash',
              lab: 'deepseek',
              page: 'p',
              tokens: '1000000000',
              changePercent: null,
            },
            {
              rank: 2,
              model: 'n',
              name: 'Other',
              lab: 'x',
              page: 'p',
              tokens: '5',
              changePercent: 5,
            },
          ]}
        />
        <CountryTable
          countries={[
            { rank: 2, country: 'US', tokens: '100', sharePercent: 1 },
            { rank: 1, country: 'CN', tokens: '1000000', sharePercent: 21.1 },
          ]}
        />
      </>,
    )
    expect(screen.getByText('-13%')).toHaveClass('down')
    await user.click(screen.getByRole('button', { name: 'Hôm qua' }))
    expect(screen.queryByText('-13%')).toBeNull()
    expect(screen.getByText('1.0B')).toBeTruthy()
    expect(screen.getByText('5%')).toHaveClass('up')
    await user.click(screen.getByRole('button', { name: 'Tuần qua' }))
    expect(screen.getByText('-13%')).toBeTruthy()
    const codes = screen
      .getAllByRole('cell', { name: /CN|US/ })
      .map((cell) => cell.textContent)
    expect(codes).toEqual(['CN', 'US'])
    await user.type(screen.getByLabelText('Tìm mã nước'), 'us')
    expect(screen.queryByText('CN')).toBeNull()
    expect(screen.getByText('US')).toBeTruthy()
    await user.clear(screen.getByLabelText('Tìm mã nước'))
    await user.type(screen.getByLabelText('Tìm mã nước'), 'zz')
    expect(screen.getByText('Không có quốc gia.')).toBeTruthy()
  })
})
