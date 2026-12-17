using System.Threading.RateLimiting;

namespace TaskApi.Services;

public sealed class LoginEmailRateLimiter : IDisposable
{
    private readonly PartitionedRateLimiter<string> _limiter =
        PartitionedRateLimiter.Create<string, string>(email =>
            RateLimitPartition.GetFixedWindowLimiter(
                email,
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 5,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                    AutoReplenishment = true
                }));

    public async ValueTask<bool> TryAcquireAsync(string email)
    {
        using var lease = await _limiter.AcquireAsync(
            email.Trim().ToUpperInvariant());

        return lease.IsAcquired;
    }

    public void Dispose() => _limiter.Dispose();
}