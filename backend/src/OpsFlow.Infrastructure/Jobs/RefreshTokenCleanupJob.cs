using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OpsFlow.Application.Common.Interfaces;
using OpsFlow.Infrastructure.Persistence;

namespace OpsFlow.Infrastructure.Jobs;

public sealed class RefreshTokenCleanupJob
{
    private readonly OpsFlowDbContext _db;
    private readonly IDateTimeProvider _clock;
    private readonly ILogger<RefreshTokenCleanupJob> _logger;

    public RefreshTokenCleanupJob(
        OpsFlowDbContext db,
        IDateTimeProvider clock,
        ILogger<RefreshTokenCleanupJob> logger)
    {
        _db = db;
        _clock = clock;
        _logger = logger;
    }

    [AutomaticRetry(Attempts = 2)]
    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var cutoff = _clock.UtcNow.AddDays(-30);
        var staleTokens = await _db.RefreshTokens.IgnoreQueryFilters()
            .Where(t => (t.ExpiresAtUtc < cutoff || t.RevokedAtUtc < cutoff) && !t.IsDeleted)
            .Take(500)
            .ToListAsync(cancellationToken);

        if (staleTokens.Count == 0) return;

        _db.RefreshTokens.RemoveRange(staleTokens);
        await _db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Hangfire RefreshTokenCleanupJob purged {Count} stale refresh token(s).", staleTokens.Count);
    }
}
