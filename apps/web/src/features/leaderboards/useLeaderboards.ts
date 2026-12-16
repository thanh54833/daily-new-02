import { useQuery } from '@tanstack/react-query'
import { api } from '../../lib/api'

export interface Entry {
  rank: number
  name: string
  value: number | null
  unit: string
  extra: Record<string, string>
}

export interface Board {
  key: string
  sourceId: string
  sourceName: string
  title: string
  state: 'empty' | 'ok' | 'stale' | 'error'
  fetchedAt: string | null
  error: string | null
  entries: Entry[]
}

export const useLeaderboards = () =>
  useQuery({
    queryKey: ['leaderboards'],
    queryFn: () => api<Board[]>('/api/leaderboards'),
    refetchInterval: 5 * 60_000,
  })

/** Toàn bộ entry của một board; chỉ gọi khi thẻ được mở rộng. */
export const useBoardDetail = (key: string, enabled: boolean) =>
  useQuery({
    queryKey: ['leaderboards', key],
    queryFn: () => api<Board>(`/api/leaderboards/${key}`),
    enabled,
  })
