import { expect, it } from 'vitest'
import { groupBySource } from './groupBySource'
import type { Board } from './useLeaderboards'

const b = (key: string, sourceId: string, sourceName: string): Board => ({
  key, sourceId, sourceName, title: key, state: 'ok', fetchedAt: null, error: null, entries: [],
})

it('groups boards by source keeping first-seen source order and board order', () => {
  const groups = groupBySource([
    b('o/1', 'opencode', 'OpenCode Data'),
    b('r/1', 'openrouter', 'OpenRouter'),
    b('o/2', 'opencode', 'OpenCode Data'),
  ])
  expect(groups.map((g) => g.sourceId)).toEqual(['opencode', 'openrouter'])
  expect(groups[0].boards.map((x) => x.key)).toEqual(['o/1', 'o/2'])
  expect(groups[0].sourceName).toBe('OpenCode Data')
})

it('returns an empty list for no boards', () => {
  expect(groupBySource([])).toEqual([])
})
