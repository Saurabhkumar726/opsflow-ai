using Microsoft.Extensions.Logging;
using OpsFlow.Application.Features.Auth.Interfaces;

namespace OpsFlow.Infrastructure.Auth;

public sealed class LoggingEmailService : IEmailService
{
    private readonly ILogger<LoggingEmailService> _logger;

    public LoggingEmailService(ILogger<LoggingEmailService> logger)
    {
        _logger = logger;
    }

    public Task SendEmailVerificationAsync(
        string email,
        string fullName,
        string verificationToken,
        CancellationToken cancellationToken = default)
    {
        // Never log raw verification tokens in production; log dispatch metadata only.
        _logger.LogInformation("Queued email verification message for {Email} ({FullName}).", email, fullName);
        return Task.CompletedTask;
    }

    public Task SendPasswordResetAsync(
        string email,
        string fullName,
        string resetToken,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Queued password reset message for {Email} ({FullName}).", email, fullName);
        return Task.CompletedTask;
    }
}
