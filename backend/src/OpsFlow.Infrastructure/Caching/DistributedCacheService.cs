using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using OpsFlow.Application.Common.Interfaces;

namespace OpsFlow.Infrastructure.Caching;

public sealed class DistributedCacheService : ICacheService
{
    private static readonly TimeSpan DefaultTtl = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan VersionTtl = TimeSpan.FromHours(24);

    private readonly IDistributedCache _cache;
    private readonly ILogger<DistributedCacheService> _logger;

    public DistributedCacheService(IDistributedCache cache, ILogger<DistributedCacheService> logger)
    {
        _cache = cache;
        _logger = logger;
    }

    public async Task<T> GetOrCreateAsync<T>(
        string scope,
        string key,
        Func<CancellationToken, Task<T>> factory,
        TimeSpan? ttl = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var version = await GetOrInitVersionAsync(scope, cancellationToken);
            var fullKey = $"{scope}:{version}:{key}";
            var cached = await _cache.GetStringAsync(fullKey, cancellationToken);
            if (!string.IsNullOrEmpty(cached))
            {
                var deserialized = JsonSerializer.Deserialize<T>(cached);
                if (deserialized is not null)
                {
                    return deserialized;
                }
            }

            var value = await factory(cancellationToken);
            if (value is not null)
            {
                var payload = JsonSerializer.Serialize(value);
                await _cache.SetStringAsync(
                    fullKey,
                    payload,
                    new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = ttl ?? DefaultTtl },
                    cancellationToken);
            }

            return value;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Cache read/write failed for scope {Scope} and key {Key}; falling back to source.", scope, key);
            return await factory(cancellationToken);
        }
    }

    public async Task InvalidateScopeAsync(string scope, CancellationToken cancellationToken = default)
    {
        try
        {
            var newVersion = Guid.NewGuid().ToString("N");
            await _cache.SetStringAsync(
                VersionKey(scope),
                newVersion,
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = VersionTtl },
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Cache invalidation failed for scope {Scope}.", scope);
        }
    }

    private async Task<string> GetOrInitVersionAsync(string scope, CancellationToken ct)
    {
        var verKey = VersionKey(scope);
        var version = await _cache.GetStringAsync(verKey, ct);
        if (!string.IsNullOrEmpty(version))
        {
            return version;
        }

        version = Guid.NewGuid().ToString("N");
        await _cache.SetStringAsync(
            verKey,
            version,
            new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = VersionTtl },
            ct);
        return version;
    }

    private static string VersionKey(string scope) => $"ver:{scope}";
}
