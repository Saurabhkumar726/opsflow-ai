namespace OpsFlow.Application.Common.Models;

public sealed record ApiErrorResponse(
    bool Success,
    string Message,
    string Code,
    string TraceId);
