import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { render, screen, within } from '@testing-library/react'
import { afterEach, expect, it, vi } from 'vitest'
import App from './App'

afterEach(() => vi.unstubAllGlobals())

it('shows API status and the leaderboards', async () => {
  vi.stubGlobal(
    'fetch',
    vi.fn((url: string) =>
      Promise.resolve(
        new Response(
          JSON.stringify(
            url.endsWith('/api/ping')
              ? { status: 'ok', time: 'now' }
              : [{ key: 'a/b', sourceId: 'a', sourceName: 'Src', title: 'Top models', state: 'empty', fetchedAt: null, error: null, entries: [] }],
          ),
          { status: 200 },
        ),
      ),
    ),
  )
  render(
    <QueryClientProvider client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}>
      <App />
    </QueryClientProvider>,
  )
  expect(await screen.findByText('API status: ok')).toBeInTheDocument()
  expect(await screen.findByRole('region', { name: 'Top models' })).toBeInTheDocument()
  const nav = screen.getByRole('navigation', { name: 'Nguồn' })
  expect(within(nav).getByRole('link', { name: 'Src' })).toHaveAttribute('href', '#source-a')
})
