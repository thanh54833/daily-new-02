import '@testing-library/jest-dom/vitest'
import {
  cleanup,
  render,
  screen,
  waitFor,
  within,
} from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, describe, expect, it, vi } from 'vitest'
import type { Snapshot } from './api.ts'
import { App } from './App.tsx'

afterEach(() => {
  cleanup()
  vi.unstubAllGlobals()
})

function sample(): Snapshot {
  return {
    id: 1,
    collectedAt: '2026-12-15T05:00:00.000Z',
    upstreamUpdatedAt: '2026-12-15T04:11:00.000Z',
    summary: 'DeepSeek dẫn đầu',
    page: 'https://opencode.ai/data/',
    leaderboard: {
      pastWeek: [
        {
          rank: 1,
          model: 'm',
          name: 'DeepSeek V4.1 Flash',
          lab: 'deepseek',
          page: 'p',
          tokens: '1000000',
          changePercent: -13,
        },
      ],
      pastDay: [
        {
          rank: 1,
          model: 'm',
          name: 'DeepSeek V4.1 Flash',
          lab: 'deepseek',
          page: 'p',
          tokens: '10',
          changePercent: null,
        },
      ],
    },
    dailyTokens: [
      {
        date: '2026-12-14',
        total: '1000000000000',
        models: { flash: '1000000000000' },
      },
    ],
    weeklyTokens: [
      { date: '2026-12-08', total: '2000000', models: { flash: '2000000' } },
    ],
    dailyUniqueUsers: [
      { date: '2026-12-14', total: '10', models: { flash: '10' } },
    ],
    weeklyUniqueUsers: [
      { date: '2026-12-08', total: '20', models: { flash: '20' } },
    ],
    weeklyRetention: [
      {
        rank: 1,
        model: 'm',
        name: 'DeepSeek V4.1 Flash',
        page: 'p',
        retentionPercent: 87,
        eligibleUserWeeks: '1109280',
        retainedUserWeeks: '965515',
      },
    ],
    sessionCost: [
      { model: 'mimo', costPerSessionUsd: 0.0065, tokensPerSession: '1658248' },
    ],
    tokenPricesUsdPer1M: [
      { model: 'muse', input: 0, output: 1.5, cachedInput: 0.1 },
    ],
    cacheRatio: [
      {
        model: 'sea',
        cachedInputPercent: 98.3,
        cachedInputTokens: '3006500000000',
        uncachedInputTokens: '53100000000',
      },
    ],
    marketShare: [
      {
        date: '2026-12-14',
        tokens: '5000000000',
        labs: [{ lab: 'DeepSeek', tokens: '5000000000', sharePercent: 100 }],
      },
    ],
    weeklyMarketShare: [
      {
        date: '2026-12-08',
        tokens: '7000000000',
        labs: [{ lab: 'DeepSeek', tokens: '7000000000', sharePercent: 80 }],
      },
    ],
    countries: [{ rank: 1, country: 'CN', tokens: '100', sharePercent: 21.1 }],
  }
}

function route(
  handlers: Record<string, () => Response | Promise<Response>>,
): void {
  vi.stubGlobal(
    'fetch',
    vi.fn(async (url: string) => {
      const path = new URL(String(url)).pathname
      const handler = handlers[path]
      if (!handler) throw new Error(`Không có ${path}`)
      return handler()
    }),
  )
}

describe('App', () => {
  it('shows the empty state then all nine sections after collect', async () => {
    const user = userEvent.setup()
    const data = sample()
    let collected = false
    route({
      '/api/sources/opencode/snapshots/latest': () =>
        Response.json(collected ? { snapshot: data } : { snapshot: null }),
      '/api/sources/opencode/snapshots': () =>
        Response.json(
          collected
            ? [
                {
                  id: 1,
                  collectedAt: data.collectedAt,
                  upstreamUpdatedAt: data.upstreamUpdatedAt,
                  summary: data.summary,
                },
              ]
            : [],
        ),
      '/api/sources/opencode/collect': () => {
        collected = true
        return Response.json({
          id: 1,
          collectedAt: data.collectedAt,
          upstreamUpdatedAt: data.upstreamUpdatedAt,
          summary: data.summary,
        })
      },
      '/api/sources/opencode/snapshots/1': () => Response.json(data),
    })
    render(<App />)
    expect(await screen.findByText(/Chưa có dữ liệu/)).toBeTruthy()
    await user.click(screen.getByRole('button', { name: 'Thu thập' }))
    expect(
      (await screen.findAllByText('DeepSeek dẫn đầu')).length,
    ).toBeGreaterThan(0)
    for (const label of [
      'Bảng xếp hạng',
      'Token theo model',
      'User duy nhất',
      'Retention tuần',
      'Giá mỗi session',
      'Giá mỗi 1M token',
      'Tỷ lệ cache',
      'Thị phần lab',
      'Quốc gia',
    ]) {
      expect(screen.getByRole('region', { name: label })).toBeTruthy()
    }
    expect(screen.getByText('0.0065')).toBeTruthy()
    expect(screen.getByText('1.5')).toBeTruthy()
    expect(screen.getByText('98.3')).toBeTruthy()
    const token = screen.getByRole('region', { name: 'Token theo model' })
    await user.click(within(token).getByRole('button', { name: 'Tuần' }))
    expect(within(token).getAllByText('2.0M').length).toBeGreaterThan(0)
  })

  it('keeps the current snapshot when collect fails and while collect is running', async () => {
    const user = userEvent.setup()
    const data = sample()
    let release: (() => void) | undefined
    let collectCalls = 0
    route({
      '/api/sources/opencode/snapshots/latest': () =>
        Response.json({ snapshot: data }),
      '/api/sources/opencode/snapshots': () =>
        Response.json([
          {
            id: 1,
            collectedAt: data.collectedAt,
            upstreamUpdatedAt: data.upstreamUpdatedAt,
            summary: data.summary,
          },
          {
            id: 2,
            collectedAt: '2026-12-15T06:00:00.000Z',
            upstreamUpdatedAt: 'u',
            summary: 'mới hơn',
          },
        ]),
      '/api/sources/opencode/collect': () => {
        collectCalls += 1
        if (collectCalls === 1) {
          return Response.json(
            { detail: 'JSON không hợp lệ.' },
            { status: 422 },
          )
        }
        return new Promise((resolve) => {
          release = () =>
            resolve(
              Response.json({
                id: 2,
                collectedAt: '2026-12-15T06:00:00.000Z',
                upstreamUpdatedAt: 'u',
                summary: 'mới hơn',
              }),
            )
        })
      },
      '/api/sources/opencode/snapshots/1': () => Response.json(data),
      '/api/sources/opencode/snapshots/2': () =>
        Response.json({ ...data, id: 2, summary: 'mới hơn' }),
    })
    render(<App />)
    expect(
      (await screen.findAllByText('DeepSeek dẫn đầu')).length,
    ).toBeGreaterThan(0)
    await user.click(screen.getByRole('button', { name: 'Thu thập' }))
    expect(await screen.findByRole('alert')).toHaveTextContent(
      'JSON không hợp lệ.',
    )
    expect(screen.getAllByText('DeepSeek dẫn đầu').length).toBeGreaterThan(0)
    await user.click(screen.getByRole('button', { name: 'Thu thập' }))
    expect(screen.getByRole('button', { name: 'Đang thu thập' })).toBeDisabled()
    release?.()
    expect(await screen.findByText('mới hơn')).toBeTruthy()
  })

  it('shows a boot error and a select error without dropping the open snapshot', async () => {
    route({
      '/api/sources/opencode/snapshots/latest': () =>
        new Response('not-json', { status: 200 }),
      '/api/sources/opencode/snapshots': () => Response.json([]),
    })
    const first = render(<App />)
    expect(await screen.findByRole('alert')).toHaveTextContent('Có lỗi.')
    first.unmount()

    const data = sample()
    route({
      '/api/sources/opencode/snapshots/latest': () =>
        Response.json({ snapshot: data }),
      '/api/sources/opencode/snapshots': () =>
        Response.json([
          {
            id: 1,
            collectedAt: data.collectedAt,
            upstreamUpdatedAt: data.upstreamUpdatedAt,
            summary: data.summary,
          },
          {
            id: 9,
            collectedAt: '2026-12-14T00:00:00.000Z',
            upstreamUpdatedAt: 'u',
            summary: 'cũ',
          },
        ]),
      '/api/sources/opencode/snapshots/9': () =>
        Response.json({ detail: 'Không có snapshot này.' }, { status: 404 }),
    })
    render(<App />)
    expect(
      (await screen.findAllByText('DeepSeek dẫn đầu')).length,
    ).toBeGreaterThan(0)
    await userEvent.selectOptions(screen.getByLabelText('Lần thu'), '9')
    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Không có snapshot này.',
    )
    expect(screen.getAllByText('DeepSeek dẫn đầu').length).toBeGreaterThan(0)
  })

  it('ignores a response that arrives after unmount', async () => {
    let resolveLatest: ((response: Response) => void) | undefined
    let resolveList: ((response: Response) => void) | undefined
    vi.stubGlobal(
      'fetch',
      vi.fn(
        (url: string) =>
          new Promise<Response>((resolve) => {
            if (String(url).endsWith('/latest')) resolveLatest = resolve
            else resolveList = resolve
          }),
      ),
    )
    const view = render(<App />)
    view.unmount()
    resolveLatest?.(Response.json({ snapshot: null }))
    resolveList?.(Response.json([]))
    await waitFor(() => {
      expect(resolveLatest).toBeTypeOf('function')
    })
  })

  it('ignores a boot failure that arrives after unmount', async () => {
    const rejects: Array<(reason: Error) => void> = []
    vi.stubGlobal(
      'fetch',
      vi.fn(
        () =>
          new Promise<Response>((_, reject) => {
            rejects.push(reject)
          }),
      ),
    )
    const view = render(<App />)
    await waitFor(() => expect(rejects.length).toBe(2))
    view.unmount()
    for (const reject of rejects) reject(new Error('late'))
  })
})
