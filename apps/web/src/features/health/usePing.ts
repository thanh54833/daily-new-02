import { useQuery } from '@tanstack/react-query'
import { api } from '../../lib/api'

export interface Ping {
  status: string
  time: string
}

export const usePing = () =>
  useQuery({ queryKey: ['ping'], queryFn: () => api<Ping>('/api/ping') })
