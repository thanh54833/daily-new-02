import { describe, expect, it } from 'vitest'
import { formatAgo, formatValue } from './format'

describe('formatValue', () => {
  it.each([
    [84.6e12, 'tokens', '84.6T'],
    [187505000000000, 'tokens', '187.5T'],
    [1500, 'tokens', '1.5K'],
    [2e9, 'tokens', '2B'],
    [950, 'tokens', '950'],
    [0, 'tokens', '0'],
    [999_950, 'tokens', '1M'],
    [190317, 'stars', '190.3K'],
    [1545.99, 'elo', '1546'],
    [61.5, 'score', '61.5'],
    [59, 'score', '59'],
  ])('formats %s %s as %s', (v, unit, out) => {
    expect(formatValue(v, unit)).toBe(out)
  })

  it('shows a dash for null, never NaN or 0', () => {
    expect(formatValue(null, 'tokens')).toBe('—')
  })
})

describe('formatAgo', () => {
  const now = Date.parse('2026-12-16T12:00:00Z')
  it.each([
    ['2026-12-16T11:59:40Z', 'vừa xong'],
    ['2026-12-16T11:48:00Z', '12 phút trước'],
    ['2026-12-16T09:00:00Z', '3 giờ trước'],
    ['2026-12-13T12:00:00Z', '3 ngày trước'],
  ])('%s → %s', (iso, out) => {
    expect(formatAgo(iso, now)).toBe(out)
  })
})
