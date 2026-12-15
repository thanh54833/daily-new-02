import { describe, expect, it } from 'vitest'
import { formatAxis, formatToken, formatTooltip } from './formatToken.ts'

describe('formatToken', () => {
  it('formats zero, millions, billions, trillions, and an unsafe integer', () => {
    expect(formatToken('0')).toBe('0')
    expect(formatToken('999999')).toBe('999,999')
    expect(formatToken('1000000')).toBe('1.0M')
    expect(formatToken('1950000')).toBe('2.0M')
    expect(formatToken('1000000000')).toBe('1.0B')
    expect(formatToken('1000000000000')).toBe('1.0T')
    expect(formatToken('9007199254740993')).toBe('9007.2T')
  })

  it('rejects a token that is not an unsigned integer', () => {
    expect(() => formatToken('')).toThrow('Token không hợp lệ.')
    expect(() => formatToken('1.2')).toThrow('Token không hợp lệ.')
  })
})

describe('formatAxis', () => {
  it('formats a chart tick as a compact token count', () => {
    expect(formatAxis(0)).toBe('0')
    expect(formatAxis(2_500_000)).toBe('2.5M')
    expect(formatAxis(1.2e12)).toBe('1.2T')
  })
})

describe('formatTooltip', () => {
  it('formats a tooltip value of any type', () => {
    expect(formatTooltip('3000000')).toBe('3.0M')
    expect(formatTooltip(5)).toBe('5')
  })
})
