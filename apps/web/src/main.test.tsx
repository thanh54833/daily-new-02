import { screen } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { mount } from './main.tsx'

afterEach(() => {
  vi.unstubAllGlobals()
})

describe('mount', () => {
  it('does nothing without a root and renders into an element', async () => {
    expect(() => mount(null)).not.toThrow()
    vi.stubGlobal(
      'fetch',
      vi.fn(async (url: string) => {
        if (String(url).endsWith('/latest'))
          return Response.json({ snapshot: null })
        return Response.json([])
      }),
    )
    const element = document.createElement('div')
    document.body.append(element)
    mount(element)
    expect(await screen.findByText(/Chưa có dữ liệu/)).toBeTruthy()
  })
})
