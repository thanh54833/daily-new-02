const units: Array<[bigint, string]> = [
  [1_000_000_000_000n, 'T'],
  [1_000_000_000n, 'B'],
  [1_000_000n, 'M'],
]

export function formatToken(raw: string): string {
  if (!/^\d+$/.test(raw)) {
    throw new Error('Token không hợp lệ.')
  }
  const value = BigInt(raw)
  for (const [unit, suffix] of units) {
    if (value >= unit) {
      const tenths = (value * 10n + unit / 2n) / unit
      const whole = tenths / 10n
      const fraction = tenths % 10n
      return `${whole.toString()}.${fraction.toString()}${suffix}`
    }
  }
  return new Intl.NumberFormat('en-US').format(value)
}

export function formatAxis(value: number): string {
  return formatToken(BigInt(Math.round(value)).toString())
}

export function formatTooltip(value: unknown): string {
  return formatAxis(Number(value))
}
