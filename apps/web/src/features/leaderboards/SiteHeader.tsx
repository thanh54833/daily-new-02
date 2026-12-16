import { usePing } from '../health/usePing'
import { groupBySource, sourceAnchor } from './groupBySource'
import { useLeaderboards } from './useLeaderboards'

export function SiteHeader() {
  const ping = usePing()
  const boards = useLeaderboards()
  const sources = boards.data ? groupBySource(boards.data) : []

  return (
    <header className="strip">
      <div className="strip-in">
        <a className="mark" href="/">Leaderboards</a>
        {sources.length > 0 && (
          <nav aria-label="Nguồn">
            {sources.map((s) => (
              <a key={s.sourceId} href={`#${sourceAnchor(s.sourceId)}`}>{s.sourceName}</a>
            ))}
          </nav>
        )}
        <span className="probe strip-status" role="status">
          {ping.isPending && 'Probing API…'}
          {ping.error && <span role="alert">API unreachable</span>}
          {ping.data && <span>API status: {ping.data.status}</span>}
        </span>
      </div>
    </header>
  )
}
