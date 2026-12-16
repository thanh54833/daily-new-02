const UNITS: [number, string][] = [
  [1e12, 'T'],
  [1e9, 'B'],
  [1e6, 'M'],
  [1e3, 'K'],
]

const trim = (n: number) => String(Number(n.toFixed(1)))

function compact(value: number): string {
  for (let i = 0; i < UNITS.length; i++) {
    const [size, suffix] = UNITS[i]
    if (Math.abs(value) >= size) {
      const text = trim(value / size)
      // 999.95K làm tròn thành "1000K": nhảy lên đơn vị lớn hơn.
      if (Number(text) >= 1000 && i > 0) return `${trim(value / UNITS[i - 1][0])}${UNITS[i - 1][1]}`
      return `${text}${suffix}`
    }
  }
  return trim(value)
}

export function formatValue(value: number | null, unit: string): string {
  if (value === null || !Number.isFinite(value)) return '—'
  if (unit === 'elo') return String(Math.round(value))
  if (unit === 'score') return trim(value)
  return compact(value)
}

export function formatAgo(iso: string, nowMs: number): string {
  const seconds = Math.max(0, Math.round((nowMs - Date.parse(iso)) / 1000))
  if (seconds < 60) return 'vừa xong'
  const minutes = Math.floor(seconds / 60)
  if (minutes < 60) return `${minutes} phút trước`
  const hours = Math.floor(minutes / 60)
  if (hours < 24) return `${hours} giờ trước`
  return `${Math.floor(hours / 24)} ngày trước`
}
