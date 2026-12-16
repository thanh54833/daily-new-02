import type { Board } from './useLeaderboards'

export interface SourceGroup {
  sourceId: string
  sourceName: string
  boards: Board[]
}

export function groupBySource(boards: Board[]): SourceGroup[] {
  const groups = new Map<string, SourceGroup>()
  for (const b of boards) {
    const g = groups.get(b.sourceId) ?? { sourceId: b.sourceId, sourceName: b.sourceName, boards: [] }
    g.boards.push(b)
    groups.set(b.sourceId, g)
  }
  return [...groups.values()]
}

export const sourceAnchor = (sourceId: string) => `source-${sourceId}`
