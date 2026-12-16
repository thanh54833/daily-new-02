using System.Collections.Concurrent;

namespace Api.Features.Leaderboards;

/// <summary>Giới hạn refresh tay: tối thiểu 1 phút giữa hai lần cho cùng một nguồn.</summary>
public sealed class RefreshCooldown(TimeProvider clock)
{
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(1);
    private readonly ConcurrentDictionary<string, DateTimeOffset> _last = new();

    /// <summary>true nếu được phép (và ghi nhận lần này); false kèm thời gian còn phải chờ.</summary>
    public bool TryAcquire(string sourceId, out TimeSpan retryAfter)
    {
        var now = clock.GetUtcNow();
        var allowed = true;
        var wait = TimeSpan.Zero;
        _last.AddOrUpdate(sourceId, now, (_, prev) =>
        {
            if (now - prev < Window)
            {
                allowed = false;
                wait = Window - (now - prev);
                return prev;
            }

            return now;
        });
        retryAfter = wait;
        return allowed;
    }
}
