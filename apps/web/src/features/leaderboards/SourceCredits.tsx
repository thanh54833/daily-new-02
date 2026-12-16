import { useLeaderboards } from './useLeaderboards'
import { groupBySource } from './groupBySource'

interface Credit {
  href: string
  note?: string
}

// Ghi nguồn: LMArena (CC BY 4.0) và Artificial Analysis yêu cầu bắt buộc.
const CREDITS: Record<string, Credit> = {
  opencode: { href: 'https://opencode.ai/data/' },
  openrouter: { href: 'https://openrouter.ai/rankings' },
  arena: { href: 'https://huggingface.co/datasets/lmarena-ai/leaderboard-dataset', note: 'dữ liệu CC BY 4.0, qua Hugging Face' },
  skillssh: { href: 'https://www.skills.sh/' },
  openrouterapps: { href: 'https://openrouter.ai/apps' },
  github: { href: 'https://github.com/' },
  artificialanalysis: { href: 'https://artificialanalysis.ai/', note: 'chỉ dùng nội bộ' },
}

export function SourceCredits() {
  const { data } = useLeaderboards()
  if (!data || data.length === 0) return null
  return (
    <footer className="credits">
      <span className="credits-label">Nguồn dữ liệu</span>
      <ul>
        {groupBySource(data).map((g) => {
          const credit = CREDITS[g.sourceId]
          return (
            <li key={g.sourceId}>
              {credit ? <a href={credit.href} target="_blank" rel="noreferrer">{g.sourceName}</a> : g.sourceName}
              {credit?.note && <span className="credits-note"> ({credit.note})</span>}
            </li>
          )
        })}
      </ul>
    </footer>
  )
}
