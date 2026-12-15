export function resolveBase(configured: string | undefined): string {
  if (configured && configured.length > 0) {
    return configured
  }
  return 'http://localhost:5080'
}

export function apiBase(): string {
  return resolveBase(import.meta.env.VITE_API_BASE_URL)
}

export class ApiError extends Error {
  constructor(message: string) {
    super(message)
    this.name = 'ApiError'
  }
}

export interface LeaderboardEntry {
  rank: number
  model: string
  name: string
  lab: string
  page: string
  tokens: string
  changePercent: number | null
}

export interface SeriesPoint {
  date: string
  total: string
  models: Record<string, string>
}

export interface RetentionEntry {
  rank: number
  model: string
  name: string
  page: string
  retentionPercent: number
  eligibleUserWeeks: string
  retainedUserWeeks: string
}

export interface SessionCostEntry {
  model: string
  costPerSessionUsd: number
  tokensPerSession: string
}

export interface TokenPriceEntry {
  model: string
  input: number
  output: number
  cachedInput: number
}

export interface CacheRatioEntry {
  model: string
  cachedInputPercent: number
  cachedInputTokens: string
  uncachedInputTokens: string
}

export interface LabShare {
  lab: string
  tokens: string
  sharePercent: number
}

export interface MarketPoint {
  date: string
  tokens: string
  labs: LabShare[]
}

export interface CountryEntry {
  rank: number
  country: string
  tokens: string
  sharePercent: number
}

export interface Snapshot {
  id: number
  collectedAt: string
  upstreamUpdatedAt: string
  summary: string
  page: string
  leaderboard: { pastWeek: LeaderboardEntry[]; pastDay: LeaderboardEntry[] }
  dailyTokens: SeriesPoint[]
  weeklyTokens: SeriesPoint[]
  dailyUniqueUsers: SeriesPoint[]
  weeklyUniqueUsers: SeriesPoint[]
  weeklyRetention: RetentionEntry[]
  sessionCost: SessionCostEntry[]
  tokenPricesUsdPer1M: TokenPriceEntry[]
  cacheRatio: CacheRatioEntry[]
  marketShare: MarketPoint[]
  weeklyMarketShare: MarketPoint[]
  countries: CountryEntry[]
}

export interface SnapshotSummary {
  id: number
  collectedAt: string
  upstreamUpdatedAt: string
  summary: string
}

export interface CollectResult {
  id: number
  collectedAt: string
  upstreamUpdatedAt: string
  summary: string
}

async function problemDetail(response: Response): Promise<string> {
  try {
    const body = (await response.json()) as { detail?: unknown }
    if (typeof body.detail === 'string' && body.detail.length > 0) {
      return body.detail
    }
  } catch {
    return `Lỗi ${response.status}`
  }
  return `Lỗi ${response.status}`
}

async function request<T>(url: string, init?: RequestInit): Promise<T> {
  let response: Response
  try {
    response = await fetch(url, init)
  } catch {
    throw new ApiError('Không gọi được API.')
  }
  if (!response.ok) {
    throw new ApiError(await problemDetail(response))
  }
  return (await response.json()) as T
}

export function getLatest(
  base: string,
): Promise<{ snapshot: Snapshot | null }> {
  return request(`${base}/api/sources/opencode/snapshots/latest`)
}

export function listSnapshots(base: string): Promise<SnapshotSummary[]> {
  return request(`${base}/api/sources/opencode/snapshots`)
}

export function collect(base: string): Promise<CollectResult> {
  return request(`${base}/api/sources/opencode/collect`, { method: 'POST' })
}

export function getSnapshot(base: string, id: number): Promise<Snapshot> {
  return request(`${base}/api/sources/opencode/snapshots/${id}`)
}
