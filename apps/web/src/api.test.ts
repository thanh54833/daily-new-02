import { afterEach, describe, expect, it, vi } from 'vitest'
import {
  ApiError,
  collect,
  getLatest,
  getSnapshot,
  listSnapshots,
  resolveBase,
} from './api.ts'

afterEach(() => {
  vi.unstubAllGlobals()
})

function jsonResponse(body: unknown, status = 200): Response {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'content-type': 'application/json' },
  })
}

describe('api', () => {
  it('uses the configured base or localhost', () => {
    expect(resolveBase(undefined)).toBe('http://localhost:5080')
    expect(resolveBase('')).toBe('http://localhost:5080')
    expect(resolveBase('http://127.0.0.1:5080')).toBe('http://127.0.0.1:5080')
  })

  it('reads latest, list, snapshot, and collect', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn(async (url: string, init?: RequestInit) => {
        if (String(url).endsWith('/collect')) {
          expect(init?.method).toBe('POST')
          return jsonResponse({
            id: 3,
            collectedAt: 'c',
            upstreamUpdatedAt: 'u',
            summary: 's',
          })
        }
        if (String(url).endsWith('/latest'))
          return jsonResponse({ snapshot: null })
        if (String(url).endsWith('/snapshots/3')) return jsonResponse({ id: 3 })
        return jsonResponse([])
      }),
    )
    expect((await getLatest('http://api')).snapshot).toBeNull()
    expect(await listSnapshots('http://api')).toEqual([])
    expect((await getSnapshot('http://api', 3)).id).toBe(3)
    expect((await collect('http://api')).id).toBe(3)
  })

  it('surfaces problem details, empty details, bad json, and network errors', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn(async () => jsonResponse({ detail: 'thiếu countries' }, 422)),
    )
    await expect(collect('http://api')).rejects.toThrow('thiếu countries')

    vi.stubGlobal(
      'fetch',
      vi.fn(async () => jsonResponse({ detail: '' }, 422)),
    )
    await expect(collect('http://api')).rejects.toThrow('Lỗi 422')

    vi.stubGlobal(
      'fetch',
      vi.fn(async () => jsonResponse({ detail: 1 }, 500)),
    )
    await expect(collect('http://api')).rejects.toThrow('Lỗi 500')

    vi.stubGlobal(
      'fetch',
      vi.fn(async () => new Response('nope', { status: 502 })),
    )
    await expect(collect('http://api')).rejects.toThrow('Lỗi 502')

    vi.stubGlobal(
      'fetch',
      vi.fn(async () => {
        throw new Error('offline')
      }),
    )
    await expect(collect('http://api')).rejects.toBeInstanceOf(ApiError)
    await expect(collect('http://api')).rejects.toThrow('Không gọi được API.')
  })
})
