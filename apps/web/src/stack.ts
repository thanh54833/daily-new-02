import type { MarketPoint, SeriesPoint } from './api.ts'

export interface StackPoint {
  date: string
  total: string
  parts: Record<string, string>
}

export function seriesToStack(points: SeriesPoint[]): StackPoint[] {
  return points.map((point) => ({
    date: point.date,
    total: point.total,
    parts: point.models,
  }))
}

export function marketToStack(points: MarketPoint[]): StackPoint[] {
  return points.map((point) => ({
    date: point.date,
    total: point.tokens,
    parts: Object.fromEntries(point.labs.map((lab) => [lab.lab, lab.tokens])),
  }))
}
