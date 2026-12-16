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

function show(response: Board[] | Response, detail?: Board) {
  vi.stubGlobal(
    'fetch',
    vi.fn((url: string) => {
      if (detail && url.endsWith(`/api/leaderboards/${detail.key}`)) {
        return Promise.resolve(new Response(JSON.stringify(detail), { status: 200 }))
      }
      return Promise.resolve(
        response instanceof Response ? response.clone() : new Response(JSON.stringify(response), { status: 200 }),
      )
    }),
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

it('separates boards into one section per source, each with a heading', async () => {
  show([
    board({ key: 'a/1', sourceId: 'a', sourceName: 'Source A', title: 'Board A1' }),
    board({ key: 'a/2', sourceId: 'a', sourceName: 'Source A', title: 'Board A2' }),
    board({ key: 'b/1', sourceId: 'b', sourceName: 'Source B', title: 'Board B1' }),
  ])
  const a = await screen.findByRole('region', { name: 'Source A' })
  const bSec = screen.getByRole('region', { name: 'Source B' })
  expect(a).toHaveAttribute('id', 'source-a')
  expect(within(a).getByText('2 bảng')).toBeInTheDocument()
  expect(within(a).getByRole('region', { name: 'Board A1' })).toBeInTheDocument()
  expect(within(a).queryByRole('region', { name: 'Board B1' })).not.toBeInTheDocument()
  expect(within(bSec).getByRole('region', { name: 'Board B1' })).toBeInTheDocument()
})

it('shows 5 rows and expands to the full list from the detail endpoint', async () => {
  const ten = Array.from({ length: 10 }, (_, i) => entry(i + 1))
  const all = Array.from({ length: 18 }, (_, i) => entry(i + 1))
  show([board({ entries: ten })], board({ entries: all }))
  const card = await screen.findByRole('region', { name: 'Top models today' })
  expect(within(card).getAllByRole('row')).toHaveLength(6)
  await userEvent.click(within(card).getByRole('button', { name: 'Xem thêm' }))
  expect(await within(card).findByText('Model 18')).toBeInTheDocument()
  expect(within(card).getAllByRole('row')).toHaveLength(19)
  expect(within(card).getByRole('button', { name: 'Thu gọn' })).toHaveAttribute('aria-expanded', 'true')
})

it('falls back to the 10 rows already loaded when the detail request fails', async () => {
  const ten = Array.from({ length: 10 }, (_, i) => entry(i + 1))
  show([board({ entries: ten })])
  const card = await screen.findByRole('region', { name: 'Top models today' })
  await userEvent.click(within(card).getByRole('button', { name: 'Xem thêm' }))
  expect(within(card).getAllByRole('row')).toHaveLength(11)
})

it('shows a page-level alert when the request fails', async () => {
  show(new Response('boom', { status: 500 }))
  expect(await screen.findByRole('alert')).toHaveTextContent('Không tải được')
})
