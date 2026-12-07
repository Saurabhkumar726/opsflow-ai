using System.Diagnostics;
using System.Net;
using System.Text.Json;
using OpsFlow.Application.Common.Models;

namespace OpsFlow.API.Middleware;

public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            var traceId = Activity.Current?.Id ?? context.TraceIdentifier;
            _logger.LogError(ex, "Unhandled exception. TraceId: {TraceId}", traceId);

            context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
            context.Response.ContentType = "application/json";

            var error = new ApiErrorResponse(
                Success: false,
                Message: "An unexpected error occurred.",
                Code: "INTERNAL_SERVER_ERROR",
                TraceId: traceId);

            await context.Response.WriteAsync(JsonSerializer.Serialize(error));
        }
    }
}
