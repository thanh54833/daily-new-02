import { describe, expect, it } from 'vitest'
import { formatTime } from './formatTime.ts'

describe('formatTime', () => {
  it('formats an ISO time in Vietnamese locale', () => {
    expect(formatTime('2026-12-15T05:00:00.000Z')).toMatch(/2026/)
  })
})
