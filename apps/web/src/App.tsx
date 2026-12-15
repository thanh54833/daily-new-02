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
import { formatTime } from './formatTime.ts'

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
    <>
      <header className="topbar">
        <div className="topbar-inner">
          <h1 className="brand">
            <span className="brand-mark" aria-hidden="true" />
            OpenCode Data
          </h1>
          <div className="topbar-actions">
            <label className="field">
              <span>Lần thu</span>
              <select
                aria-label="Lần thu"
                value={snapshot?.id ?? ''}
                disabled={list.length === 0}
                onChange={(event) => void onSelect(Number(event.target.value))}
              >
                {list.map((item) => (
                  <option key={item.id} value={item.id}>
                    {formatTime(item.collectedAt)}
                  </option>
                ))}
              </select>
            </label>
            <button
              type="button"
              className="primary"
              onClick={() => void onCollect()}
              disabled={collecting || booting}
            >
              {collecting ? 'Đang thu thập' : 'Thu thập'}
            </button>
          </div>
        </div>
      </header>
      <main>
        {error ? (
          <p role="alert" className="alert">
            {error}
          </p>
        ) : null}
        {booting ? <p className="state">Đang tải</p> : null}
        {!booting && snapshot === null ? (
          <p className="state empty">
            Chưa có dữ liệu. Bấm Thu thập để lấy metric OpenCode.
          </p>
        ) : null}
        {snapshot ? <Dashboard snapshot={snapshot} /> : null}
      </main>
    </>
  )
}

function Dashboard({ snapshot }: { snapshot: Snapshot }) {
  return (
    <>
      <section className="hero" aria-label="Tổng quan">
        <p className="hero-summary">{snapshot.summary}</p>
        <dl className="hero-meta">
          <div>
            <dt>OpenCode cập nhật</dt>
            <dd>
              <time dateTime={snapshot.upstreamUpdatedAt}>
                {formatTime(snapshot.upstreamUpdatedAt)}
              </time>
            </dd>
          </div>
          <div>
            <dt>Thu lúc</dt>
            <dd>
              <time dateTime={snapshot.collectedAt}>
                {formatTime(snapshot.collectedAt)}
              </time>
            </dd>
          </div>
        </dl>
      </section>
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
      <div className="grid-2">
        <section aria-label="Retention tuần" className="card">
          <h2>Retention tuần</h2>
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Model</th>
                  <th>Retention %</th>
                  <th>User-tuần đủ điều kiện</th>
                </tr>
              </thead>
              <tbody>
                {snapshot.weeklyRetention.map((row) => (
                  <tr key={row.model}>
                    <td>{row.name}</td>
                    <td>
                      {row.retentionPercent}
                      <span className="meter" aria-hidden="true">
                        <span style={{ width: `${row.retentionPercent}%` }} />
                      </span>
                    </td>
                    <td>{formatToken(row.eligibleUserWeeks)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </section>
        <section aria-label="Giá mỗi session" className="card">
          <h2>Giá mỗi session</h2>
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Model</th>
                  <th>USD / session</th>
                  <th>Token / session</th>
                </tr>
              </thead>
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
          </div>
        </section>
        <section aria-label="Giá mỗi 1M token" className="card">
          <h2>Giá mỗi 1M token</h2>
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Model</th>
                  <th>Input</th>
                  <th>Output</th>
                  <th>Cached</th>
                </tr>
              </thead>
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
          </div>
        </section>
        <section aria-label="Tỷ lệ cache" className="card">
          <h2>Tỷ lệ cache</h2>
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Model</th>
                  <th>Cache %</th>
                  <th>Token cache</th>
                  <th>Token không cache</th>
                </tr>
              </thead>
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
          </div>
        </section>
      </div>
      <PeriodChart
        label="Thị phần lab"
        daily={marketToStack(snapshot.marketShare)}
        weekly={marketToStack(snapshot.weeklyMarketShare)}
      />
      <CountryTable countries={snapshot.countries} />
    </>
  )
}
