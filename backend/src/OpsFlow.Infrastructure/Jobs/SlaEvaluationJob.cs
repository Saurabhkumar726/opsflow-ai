using Hangfire;
using Microsoft.Extensions.Logging;
using OpsFlow.Application.Features.Sla.Interfaces;

namespace OpsFlow.Infrastructure.Jobs;

public sealed class SlaEvaluationJob
{
    private readonly ISlaService _slaService;
    private readonly ILogger<SlaEvaluationJob> _logger;

    public SlaEvaluationJob(ISlaService slaService, ILogger<SlaEvaluationJob> logger)
    {
        _slaService = slaService;
        _logger = logger;
    }

    [AutomaticRetry(Attempts = 3)]
    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var updated = await _slaService.EvaluateActiveSlasAsync(cancellationToken);
        _logger.LogInformation("Hangfire SlaEvaluationJob completed. Updated {Count} SLA record(s).", updated);
    }
}
