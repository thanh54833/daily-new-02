import { useState, type ReactNode } from 'react'
import { Bar, BarChart, Legend, Tooltip, XAxis, YAxis } from 'recharts'
import type { CountryEntry, LeaderboardEntry } from './api.ts'
import { formatAxis, formatToken, formatTooltip } from './formatToken.ts'
import type { StackPoint } from './stack.ts'

const colors = [
  '#6366f1',
  '#f59e0b',
  '#10b981',
  '#ec4899',
  '#06b6d4',
  '#a855f7',
  '#ef4444',
  '#84cc16',
  '#3b82f6',
  '#f97316',
  '#14b8a6',
  '#94a3b8',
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
    return <p className="state">Không có điểm.</p>
  }
  return (
    <>
      <BarChart responsive style={{ width: '100%', height: 280 }} data={rows}>
        <XAxis dataKey="date" tickLine={false} axisLine={false} />
        <YAxis
          tickLine={false}
          axisLine={false}
          width={56}
          tickFormatter={formatAxis}
        />
        <Tooltip
          formatter={formatTooltip}
          cursor={{ fill: 'rgba(127,127,127,0.12)' }}
        />
        <Legend />
        {keys.map((key, index) => (
          <Bar
            key={key}
            dataKey={key}
            stackId="usage"
            fill={colors[index % colors.length]}
          />
        ))}
      </BarChart>
      <div className="table-wrap">
        <table className="series">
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
      </div>
    </>
  )
}

function Segmented({ children }: { children: ReactNode }) {
  return (
    <div className="segmented" role="group">
      {children}
    </div>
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
    <section aria-label={label} className="card">
      <div className="card-head">
        <h2>{label}</h2>
        <Segmented>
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
        </Segmented>
      </div>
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
    <section aria-label="Bảng xếp hạng" className="card">
      <div className="card-head">
        <h2>Bảng xếp hạng</h2>
        <Segmented>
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
        </Segmented>
      </div>
      <div className="table-wrap">
        <table className="ranked">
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
                <td>
                  <span className="rank">{row.rank}</span>
                </td>
                <td>{row.name}</td>
                <td>{formatToken(row.tokens)}</td>
                <td>
                  {row.changePercent === null ? (
                    ''
                  ) : (
                    <span className={row.changePercent < 0 ? 'down' : 'up'}>
                      {`${row.changePercent}%`}
                    </span>
                  )}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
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
    <section aria-label="Quốc gia" className="card">
      <div className="card-head">
        <h2>Quốc gia</h2>
        <input
          type="search"
          placeholder="Tìm mã nước"
          aria-label="Tìm mã nước"
          value={query}
          onChange={(event) => setQuery(event.target.value)}
        />
      </div>
      {rows.length === 0 ? (
        <p className="state">Không có quốc gia.</p>
      ) : (
        <div className="table-wrap">
          <table className="ranked">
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
        </div>
      )}
    </section>
  )
}
