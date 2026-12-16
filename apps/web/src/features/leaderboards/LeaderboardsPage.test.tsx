import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, expect, it, vi } from 'vitest'
import type { Board } from './useLeaderboards'
import { LeaderboardsPage } from './LeaderboardsPage'

afterEach(() => vi.unstubAllGlobals())

const entry = (rank: number, over: Partial<Board['entries'][number]> = {}) => ({
  rank,
  name: `Model ${rank}`,
  value: rank * 1e12,
  unit: 'tokens',
  extra: {},
  ...over,
})

const board = (over: Partial<Board> = {}): Board => ({
  key: 'fake/main',
  sourceId: 'fake',
  sourceName: 'Fake Source',
  title: 'Top models today',
  state: 'ok',
  fetchedAt: new Date().toISOString(),
  error: null,
  entries: [entry(1), entry(2), entry(3)],
  ...over,
})

function show(response: Board[] | Response) {
  vi.stubGlobal(
    'fetch',
    vi.fn().mockResolvedValue(
      response instanceof Response ? response : new Response(JSON.stringify(response), { status: 200 }),
    ),
  )
  render(
    <QueryClientProvider client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}>
      <LeaderboardsPage />
    </QueryClientProvider>,
  )
}

it('shows a loading status first', () => {
  vi.stubGlobal('fetch', vi.fn(() => new Promise(() => {})))
  render(
    <QueryClientProvider client={new QueryClient()}>
      <LeaderboardsPage />
    </QueryClientProvider>,
  )
  expect(screen.getByRole('status')).toHaveTextContent('Đang tải')
})

it('renders a card per board with rows in rank order and formatted values', async () => {
  show([board()])
  const card = await screen.findByRole('region', { name: 'Top models today' })
  expect(within(card).getByText('Fake Source')).toBeInTheDocument()
  const rows = within(card).getAllByRole('row').slice(1)
  expect(rows).toHaveLength(3)
  expect(within(rows[0]).getByText('Model 1')).toBeInTheDocument()
  expect(within(rows[0]).getByText('1T')).toBeInTheDocument()
})

it('shows an empty message for a board without data', async () => {
  show([board({ state: 'empty', fetchedAt: null, entries: [] })])
  expect(await screen.findByText('Chưa có dữ liệu')).toBeInTheDocument()
})

it('shows the source error as an alert and keeps the old rows', async () => {
  show([board({ state: 'error', error: 'OpenRouter: bảng chỉ có 3 dòng' })])
  const alert = await screen.findByRole('alert')
  expect(alert).toHaveTextContent('OpenRouter: bảng chỉ có 3 dòng')
  expect(screen.getByText('Model 1')).toBeInTheDocument()
})

it('labels a stale board and still lists rows', async () => {
  show([board({ state: 'stale' })])
  expect(await screen.findByText('Dữ liệu cũ')).toBeInTheDocument()
  expect(screen.getByText('Model 2')).toBeInTheDocument()
})

it('renders a null value as a dash', async () => {
  show([board({ entries: [entry(1, { value: null })] })])
  const row = (await screen.findAllByRole('row'))[1]
  expect(within(row).getByText('—')).toBeInTheDocument()
  expect(screen.queryByText('NaN')).not.toBeInTheDocument()
})

it('shows 5 rows and expands to 10 on request', async () => {
  show([board({ entries: Array.from({ length: 10 }, (_, i) => entry(i + 1)) })])
  const card = await screen.findByRole('region', { name: 'Top models today' })
  expect(within(card).getAllByRole('row')).toHaveLength(6)
  await userEvent.click(within(card).getByRole('button', { name: 'Xem thêm' }))
  expect(within(card).getAllByRole('row')).toHaveLength(11)
  expect(within(card).getByRole('button', { name: 'Thu gọn' })).toHaveAttribute('aria-expanded', 'true')
})

it('shows a page-level alert when the request fails', async () => {
  show(new Response('boom', { status: 500 }))
  expect(await screen.findByRole('alert')).toHaveTextContent('Không tải được')
})
