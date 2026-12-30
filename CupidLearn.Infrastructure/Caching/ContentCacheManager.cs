using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Primitives;

namespace CupidLearn.Infrastructure.Caching;

public class ContentCacheManager(IMemoryCache cache)
{
    private static readonly TimeSpan DefaultTtl = TimeSpan.FromMinutes(10);
    private readonly Lock _lock = new();
    private CancellationTokenSource _resetToken = new();

    public Task<T> GetOrCreateAsync<T>(string key, Func<Task<T>> factory)
    {
        return cache.GetOrCreateAsync(key, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = DefaultTtl;
            entry.AddExpirationToken(new CancellationChangeToken(_resetToken.Token));
            return await factory();
        })!;
    }

    public void InvalidateAll()
    {
        lock (_lock)
        {
            var previous = _resetToken;
            _resetToken = new CancellationTokenSource();
            previous.Cancel();
            previous.Dispose();
        }
    }
}
