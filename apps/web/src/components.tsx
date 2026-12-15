import { useState } from 'react'
import { Bar, BarChart, Tooltip, XAxis, YAxis } from 'recharts'
import type { CountryEntry, LeaderboardEntry } from './api.ts'
import { formatToken } from './formatToken.ts'
import type { StackPoint } from './stack.ts'

const colors = [
  '#1f4b99',
  '#c4552a',
  '#2f7d4a',
  '#6b4c9a',
  '#b08900',
  '#0f6f8a',
]

function keysOf(points: StackPoint[]): string[] {
  const keys = new Set<string>()
  for (const point of points) {
    for (const key of Object.keys(point.parts)) {
      keys.add(key)
    }
  }
  return [...keys]
}

export function StackChart({ points }: { points: StackPoint[] }) {
  const keys = keysOf(points)
  const rows = points.map((point) => {
    const row: Record<string, string | number> = { date: point.date }
    for (const key of keys) {
      row[key] = Number(point.parts[key] ?? '0')
    }
    return row
  })
  if (rows.length === 0) {
    return <p>Không có điểm.</p>
  }
  return (
    <>
      <BarChart width={640} height={240} data={rows}>
        <XAxis dataKey="date" />
        <YAxis />
        <Tooltip />
        {keys.map((key, index) => (
          <Bar
            key={key}
            dataKey={key}
            stackId="usage"
            fill={colors[index % colors.length]}
          />
        ))}
      </BarChart>
      <table>
        <thead>
          <tr>
            <th>Ngày</th>
            {keys.map((key) => (
              <th key={key}>{key}</th>
            ))}
            <th>Tổng</th>
          </tr>
        </thead>
        <tbody>
          {points.map((point) => (
            <tr key={point.date}>
              <td>{point.date}</td>
              {keys.map((key) => (
                <td key={key}>{formatToken(point.parts[key] ?? '0')}</td>
              ))}
              <td>{formatToken(point.total)}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </>
  )
}

export function PeriodChart({
  label,
  daily,
  weekly,
}: {
  label: string
  daily: StackPoint[]
  weekly: StackPoint[]
}) {
  const [period, setPeriod] = useState<'day' | 'week'>('day')
  const points = period === 'day' ? daily : weekly
  return (
    <section aria-label={label}>
      <h2>{label}</h2>
      <button
        type="button"
        aria-pressed={period === 'day'}
        onClick={() => setPeriod('day')}
      >
        Ngày
      </button>
      <button
        type="button"
        aria-pressed={period === 'week'}
        onClick={() => setPeriod('week')}
      >
        Tuần
      </button>
      <StackChart points={points} />
    </section>
  )
}

export function Leaderboard({
  pastWeek,
  pastDay,
}: {
  pastWeek: LeaderboardEntry[]
  pastDay: LeaderboardEntry[]
}) {
  const [period, setPeriod] = useState<'week' | 'day'>('week')
  const rows = period === 'week' ? pastWeek : pastDay
  return (
    <section aria-label="Bảng xếp hạng">
      <h2>Bảng xếp hạng</h2>
      <button
        type="button"
        aria-pressed={period === 'week'}
        onClick={() => setPeriod('week')}
      >
        Tuần qua
      </button>
      <button
        type="button"
        aria-pressed={period === 'day'}
        onClick={() => setPeriod('day')}
      >
        Hôm qua
      </button>
      <table>
        <thead>
          <tr>
            <th>Hạng</th>
            <th>Model</th>
            <th>Token</th>
            <th>%</th>
          </tr>
        </thead>
        <tbody>
          {rows.map((row) => (
            <tr key={row.model}>
              <td>{row.rank}</td>
              <td>{row.name}</td>
              <td>{formatToken(row.tokens)}</td>
              <td>
                {row.changePercent === null ? '' : `${row.changePercent}%`}
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </section>
  )
}

export function CountryTable({ countries }: { countries: CountryEntry[] }) {
  const [query, setQuery] = useState('')
  const normalized = query.trim().toLowerCase()
  const rows = [...countries]
    .sort((left, right) => left.rank - right.rank)
    .filter((row) => row.country.toLowerCase().includes(normalized))
  return (
    <section aria-label="Quốc gia">
      <h2>Quốc gia</h2>
      <input
        aria-label="Tìm mã nước"
        value={query}
        onChange={(event) => setQuery(event.target.value)}
      />
      {rows.length === 0 ? (
        <p>Không có quốc gia.</p>
      ) : (
        <table>
          <thead>
            <tr>
              <th>Hạng</th>
              <th>Mã</th>
              <th>Token</th>
              <th>%</th>
            </tr>
          </thead>
          <tbody>
            {rows.map((row) => (
              <tr key={row.country}>
                <td>{row.rank}</td>
                <td>{row.country}</td>
                <td>{formatToken(row.tokens)}</td>
                <td>{row.sharePercent}</td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </section>
  )
}
