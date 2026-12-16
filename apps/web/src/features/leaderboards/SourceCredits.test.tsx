import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { render, screen, within } from '@testing-library/react'
import { afterEach, expect, it, vi } from 'vitest'
import { SourceCredits } from './SourceCredits'

afterEach(() => vi.unstubAllGlobals())

const board = (sourceId: string, sourceName: string) => ({
  key: `${sourceId}/x`, sourceId, sourceName, title: 't', state: 'ok', fetchedAt: null, error: null, entries: [],
})

it('credits each shown source with a link, and the licences that require it', async () => {
  vi.stubGlobal(
    'fetch',
    vi.fn().mockResolvedValue(
      new Response(JSON.stringify([board('arena', 'LMArena'), board('artificialanalysis', 'Artificial Analysis'), board('unknown', 'Mystery')]), { status: 200 }),
    ),
  )
  render(
    <QueryClientProvider client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}>
      <SourceCredits />
    </QueryClientProvider>,
  )
  const footer = await screen.findByRole('contentinfo')
  expect(within(footer).getByRole('link', { name: 'LMArena' })).toHaveAttribute('href', expect.stringContaining('huggingface.co'))
  expect(within(footer).getByText(/CC BY 4\.0/)).toBeInTheDocument()
  expect(within(footer).getByRole('link', { name: 'Artificial Analysis' })).toHaveAttribute('href', 'https://artificialanalysis.ai/')
  expect(within(footer).getByText('Mystery')).toBeInTheDocument()
})

it('credits skills.sh and OpenRouter Apps with links', async () => {
  vi.stubGlobal(
    'fetch',
    vi.fn().mockResolvedValue(
      new Response(JSON.stringify([board('skillssh', 'skills.sh'), board('openrouterapps', 'OpenRouter Apps')]), { status: 200 }),
    ),
  )
  render(
    <QueryClientProvider client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}>
      <SourceCredits />
    </QueryClientProvider>,
  )
  const footer = await screen.findByRole('contentinfo')
  expect(within(footer).getByRole('link', { name: 'skills.sh' })).toHaveAttribute('href', 'https://www.skills.sh/')
  expect(within(footer).getByRole('link', { name: 'OpenRouter Apps' })).toHaveAttribute('href', 'https://openrouter.ai/apps')
})
