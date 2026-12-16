import { useId } from 'react'
import { BoardCard } from './BoardCard'
import { groupBySource, sourceAnchor, type SourceGroup } from './groupBySource'
import { useLeaderboards } from './useLeaderboards'

function SourceSection({ group, nowMs }: { group: SourceGroup; nowMs: number }) {
  const titleId = useId()
  return (
    <section id={sourceAnchor(group.sourceId)} className="source" aria-labelledby={titleId}>
      <header className="source-h">
        <h2 id={titleId}>{group.sourceName}</h2>
        <span className="source-count">{group.boards.length} bảng</span>
      </header>
      <div className="boards">
        {group.boards.map((b) => (
          <BoardCard key={b.key} board={b} nowMs={nowMs} />
        ))}
      </div>
    </section>
  )
}

export function LeaderboardsPage() {
  const { data, isPending, error, dataUpdatedAt } = useLeaderboards()

  return (
    <>
      {isPending && <p role="status" className="page-note">Đang tải bảng xếp hạng…</p>}
      {error && (
        <p role="alert" className="page-note page-note-flag">
          Không tải được bảng xếp hạng. Kiểm tra API rồi thử lại.
        </p>
      )}
      {data && groupBySource(data).map((g) => <SourceSection key={g.sourceId} group={g} nowMs={dataUpdatedAt} />)}
    </>
  )
}
