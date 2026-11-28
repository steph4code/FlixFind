using System.Threading.RateLimiting;

namespace FlixFind.Import.Tmdb;

/// <summary>Shared by every request the import sends. Callers queue for a token instead of failing.</summary>
public sealed class TmdbRateLimiter(int requestsPerSecond) : IDisposable
{
    private readonly TokenBucketRateLimiter _limiter = new(new TokenBucketRateLimiterOptions
    {
        TokenLimit = requestsPerSecond,
        TokensPerPeriod = requestsPerSecond,
        ReplenishmentPeriod = TimeSpan.FromSeconds(1),
        AutoReplenishment = true,
        QueueLimit = int.MaxValue,
        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
    });

    public async ValueTask WaitAsync(CancellationToken ct)
    {
        using var lease = await _limiter.AcquireAsync(1, ct);
        if (!lease.IsAcquired)
            throw new InvalidOperationException("The TMDB rate limiter refused a request.");
    }

    public void Dispose() => _limiter.Dispose();
}

public sealed class RateLimitingHandler(TmdbRateLimiter limiter) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        await limiter.WaitAsync(ct);
        return await base.SendAsync(request, ct);
    }
}
