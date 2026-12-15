import { useEffect, useState } from 'react'
import {
  ApiError,
  apiBase,
  collect,
  getLatest,
  getSnapshot,
  listSnapshots,
  type Snapshot,
  type SnapshotSummary,
} from './api.ts'
import { CountryTable, Leaderboard, PeriodChart } from './components.tsx'
import { marketToStack, seriesToStack } from './stack.ts'
import { formatToken } from './formatToken.ts'

function message(error: unknown): string {
  if (error instanceof ApiError) {
    return error.message
  }
  return 'Có lỗi.'
}

export function App() {
  const base = apiBase()
  const [snapshot, setSnapshot] = useState<Snapshot | null>(null)
  const [list, setList] = useState<SnapshotSummary[]>([])
  const [booting, setBooting] = useState(true)
  const [collecting, setCollecting] = useState(false)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    let cancelled = false
    void (async () => {
      try {
        const [latest, history] = await Promise.all([
          getLatest(base),
          listSnapshots(base),
        ])
        if (cancelled) {
          return
        }
        setSnapshot(latest.snapshot)
        setList(history)
      } catch (caught) {
        if (!cancelled) {
          setError(message(caught))
        }
      } finally {
        if (!cancelled) {
          setBooting(false)
        }
      }
    })()
    return () => {
      cancelled = true
    }
  }, [base])

  async function onCollect() {
    setCollecting(true)
    setError(null)
    try {
      const created = await collect(base)
      const [next, history] = await Promise.all([
        getSnapshot(base, created.id),
        listSnapshots(base),
      ])
      setSnapshot(next)
      setList(history)
    } catch (caught) {
      setError(message(caught))
    } finally {
      setCollecting(false)
    }
  }

  async function onSelect(id: number) {
    setError(null)
    try {
      setSnapshot(await getSnapshot(base, id))
    } catch (caught) {
      setError(message(caught))
    }
  }

  return (
    <main>
      <header>
        <h1>OpenCode Data</h1>
        <button
          type="button"
          onClick={() => void onCollect()}
          disabled={collecting || booting}
        >
          {collecting ? 'Đang thu thập' : 'Thu thập'}
        </button>
        <label>
          Lần thu
          <select
            aria-label="Lần thu"
            value={snapshot?.id ?? ''}
            disabled={list.length === 0}
            onChange={(event) => void onSelect(Number(event.target.value))}
          >
            {list.map((item) => (
              <option key={item.id} value={item.id}>
                {item.collectedAt}
              </option>
            ))}
          </select>
        </label>
      </header>
      {error ? <p role="alert">{error}</p> : null}
      {booting ? <p>Đang tải</p> : null}
      {!booting && snapshot === null ? (
        <p>Chưa có dữ liệu. Bấm Thu thập để lấy metric OpenCode.</p>
      ) : null}
      {snapshot ? <Dashboard snapshot={snapshot} /> : null}
    </main>
  )
}

function Dashboard({ snapshot }: { snapshot: Snapshot }) {
  return (
    <>
      <p>{snapshot.summary}</p>
      <p>OpenCode cập nhật: {snapshot.upstreamUpdatedAt}</p>
      <p>Thu lúc: {snapshot.collectedAt}</p>
      <Leaderboard
        pastWeek={snapshot.leaderboard.pastWeek}
        pastDay={snapshot.leaderboard.pastDay}
      />
      <PeriodChart
        label="Token theo model"
        daily={seriesToStack(snapshot.dailyTokens)}
        weekly={seriesToStack(snapshot.weeklyTokens)}
      />
      <PeriodChart
        label="User duy nhất"
        daily={seriesToStack(snapshot.dailyUniqueUsers)}
        weekly={seriesToStack(snapshot.weeklyUniqueUsers)}
      />
      <section aria-label="Retention tuần">
        <h2>Retention tuần</h2>
        <table>
          <tbody>
            {snapshot.weeklyRetention.map((row) => (
              <tr key={row.model}>
                <td>{row.name}</td>
                <td>{row.retentionPercent}</td>
                <td>{formatToken(row.eligibleUserWeeks)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </section>
      <section aria-label="Giá mỗi session">
        <h2>Giá mỗi session</h2>
        <table>
          <tbody>
            {snapshot.sessionCost.map((row) => (
              <tr key={row.model}>
                <td>{row.model}</td>
                <td>{row.costPerSessionUsd}</td>
                <td>{formatToken(row.tokensPerSession)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </section>
      <section aria-label="Giá mỗi 1M token">
        <h2>Giá mỗi 1M token</h2>
        <table>
          <tbody>
            {snapshot.tokenPricesUsdPer1M.map((row) => (
              <tr key={row.model}>
                <td>{row.model}</td>
                <td>{row.input}</td>
                <td>{row.output}</td>
                <td>{row.cachedInput}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </section>
      <section aria-label="Tỷ lệ cache">
        <h2>Tỷ lệ cache</h2>
        <table>
          <tbody>
            {snapshot.cacheRatio.map((row) => (
              <tr key={row.model}>
                <td>{row.model}</td>
                <td>{row.cachedInputPercent}</td>
                <td>{formatToken(row.cachedInputTokens)}</td>
                <td>{formatToken(row.uncachedInputTokens)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </section>
      <PeriodChart
        label="Thị phần lab"
        daily={marketToStack(snapshot.marketShare)}
        weekly={marketToStack(snapshot.weeklyMarketShare)}
      />
      <CountryTable countries={snapshot.countries} />
    </>
  )
}
