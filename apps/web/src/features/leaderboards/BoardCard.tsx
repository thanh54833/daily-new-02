import { useId, useState } from 'react'
import { formatAgo, formatValue } from './format'
import { useBoardDetail, type Board } from './useLeaderboards'

const COLLAPSED = 5

export function BoardCard({ board, nowMs }: { board: Board; nowMs: number }) {
  const titleId = useId()
  const [expanded, setExpanded] = useState(false)
  const detail = useBoardDetail(board.key, expanded)
  const full = expanded && Array.isArray(detail.data?.entries) ? detail.data.entries : board.entries
  const visible = expanded ? full : board.entries.slice(0, COLLAPSED)
  const flagged = board.state === 'error' || board.state === 'stale'

  return (
    <section className={`panel board${flagged ? ' board-flag' : ''}`} aria-labelledby={titleId}>
      <div className="panel-h">
        {board.fetchedAt && (
          <time dateTime={board.fetchedAt} title={new Date(board.fetchedAt).toLocaleString('vi-VN')}>
            {formatAgo(board.fetchedAt, nowMs)}
          </time>
        )}
      </div>
      <div className="board-body">
        <h3 id={titleId} className="board-title">{board.title}</h3>
        {board.state === 'stale' && <p className="flag">Dữ liệu cũ</p>}
        {board.state === 'error' && (
          <p className="flag" role="alert">
            Lấy dữ liệu lỗi: {board.error ?? 'không rõ nguyên nhân'}
          </p>
        )}
        {board.entries.length === 0 ? (
          <p className="board-empty">
            {board.state === 'error' ? 'Chưa có dữ liệu cũ để hiển thị' : 'Chưa có dữ liệu'}
            {board.state === 'empty' && <span> Nguồn sẽ được lấy tự động.</span>}
          </p>
        ) : (
          <table className="rows" aria-busy={expanded && detail.isFetching}>
            <thead>
              <tr>
                <th scope="col">Hạng</th>
                <th scope="col">Tên</th>
                <th scope="col" className="num">Giá trị</th>
              </tr>
            </thead>
            <tbody>
              {visible.map((e) => (
                <tr key={`${e.rank}-${e.name}`}>
                  <td className="rank">{e.rank}</td>
                  <th scope="row" title={e.name}>{e.name}</th>
                  <td className="num">{formatValue(e.value, e.unit)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
        {board.entries.length > COLLAPSED && (
          <button type="button" className="btn btn-line more" aria-expanded={expanded} onClick={() => setExpanded((v) => !v)}>
            {expanded ? 'Thu gọn' : 'Xem thêm'}
          </button>
        )}
      </div>
    </section>
  )
}
