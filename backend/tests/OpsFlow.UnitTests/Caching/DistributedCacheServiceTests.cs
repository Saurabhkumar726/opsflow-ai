using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using OpsFlow.Infrastructure.Caching;

namespace OpsFlow.UnitTests.Caching;

public sealed class DistributedCacheServiceTests
{
    private sealed record SampleItem(string Name, int Count);

    [Fact]
    public async Task GetOrCreateAsync_ReturnsCachedValue_AndInvalidatesByScope()
    {
        var distributedCache = new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()));
        var service = new DistributedCacheService(distributedCache, NullLogger<DistributedCacheService>.Instance);

        var calls = 0;
        var first = await service.GetOrCreateAsync("kb:org1", "all", _ =>
        {
            calls++;
            return Task.FromResult(new SampleItem("Guide", calls));
        });

        var second = await service.GetOrCreateAsync("kb:org1", "all", _ =>
        {
            calls++;
            return Task.FromResult(new SampleItem("Guide", calls));
        });

        Assert.Equal(1, calls);
        Assert.Equal(first, second);

        await service.InvalidateScopeAsync("kb:org1");

        var third = await service.GetOrCreateAsync("kb:org1", "all", _ =>
        {
            calls++;
            return Task.FromResult(new SampleItem("Guide", calls));
        });

        Assert.Equal(2, calls);
        Assert.Equal(2, third.Count);
    }

    [Fact]
    public async Task GetOrCreateAsync_FallsBackToFactory_WhenCacheThrows()
    {
        var service = new DistributedCacheService(new ThrowingDistributedCache(), NullLogger<DistributedCacheService>.Instance);

        var result = await service.GetOrCreateAsync("sla:org1", "policies", _ =>
            Task.FromResult(new SampleItem("Fallback", 42)));

        Assert.Equal("Fallback", result.Name);
        Assert.Equal(42, result.Count);
    }

    private sealed class ThrowingDistributedCache : IDistributedCache
    {
        public byte[]? Get(string key) => throw new InvalidOperationException("Redis down");
        public Task<byte[]?> GetAsync(string key, CancellationToken token = default) => throw new InvalidOperationException("Redis down");
        public void Refresh(string key) => throw new InvalidOperationException("Redis down");
        public Task RefreshAsync(string key, CancellationToken token = default) => throw new InvalidOperationException("Redis down");
        public void Remove(string key) => throw new InvalidOperationException("Redis down");
        public Task RemoveAsync(string key, CancellationToken token = default) => throw new InvalidOperationException("Redis down");
        public void Set(string key, byte[] value, DistributedCacheEntryOptions options) => throw new InvalidOperationException("Redis down");
        public Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default) => throw new InvalidOperationException("Redis down");
    }
}
