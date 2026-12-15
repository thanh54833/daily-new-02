namespace Daily.Application;

public sealed record CollectAcknowledgement(
    long Id,
    string CollectedAt,
    string UpstreamUpdatedAt,
    string Summary);

public sealed record LeaderboardEntry(
    int Rank,
    string Model,
    string Name,
    string Lab,
    string Page,
    string Tokens,
    decimal? ChangePercent);

public sealed record Leaderboard(
    IReadOnlyList<LeaderboardEntry> PastWeek,
    IReadOnlyList<LeaderboardEntry> PastDay);

public sealed record SeriesPoint(
    string Date,
    string Total,
    IReadOnlyDictionary<string, string> Models);

public sealed record RetentionEntry(
    int Rank,
    string Model,
    string Name,
    string Page,
    decimal RetentionPercent,
    string EligibleUserWeeks,
    string RetainedUserWeeks);

public sealed record SessionCostEntry(string Model, decimal CostPerSessionUsd, string TokensPerSession);

public sealed record TokenPriceEntry(string Model, decimal Input, decimal Output, decimal CachedInput);

public sealed record CacheRatioEntry(
    string Model,
    decimal CachedInputPercent,
    string CachedInputTokens,
    string UncachedInputTokens);

public sealed record LabShare(string Lab, string Tokens, decimal SharePercent);

public sealed record MarketSharePoint(string Date, string Tokens, IReadOnlyList<LabShare> Labs);

public sealed record CountryEntry(int Rank, string Country, string Tokens, decimal SharePercent);

public sealed record SnapshotDetail(
    long Id,
    string CollectedAt,
    string UpstreamUpdatedAt,
    string Summary,
    string Page,
    Leaderboard Leaderboard,
    IReadOnlyList<SeriesPoint> DailyTokens,
    IReadOnlyList<SeriesPoint> WeeklyTokens,
    IReadOnlyList<SeriesPoint> DailyUniqueUsers,
    IReadOnlyList<SeriesPoint> WeeklyUniqueUsers,
    IReadOnlyList<RetentionEntry> WeeklyRetention,
    IReadOnlyList<SessionCostEntry> SessionCost,
    IReadOnlyList<TokenPriceEntry> TokenPricesUsdPer1M,
    IReadOnlyList<CacheRatioEntry> CacheRatio,
    IReadOnlyList<MarketSharePoint> MarketShare,
    IReadOnlyList<MarketSharePoint> WeeklyMarketShare,
    IReadOnlyList<CountryEntry> Countries);

public sealed record LatestSnapshot(SnapshotDetail? Snapshot);
