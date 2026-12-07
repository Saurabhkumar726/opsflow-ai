namespace OpsFlow.Application.Features.Auth.Interfaces;

public interface IEmailService
{
    Task SendEmailVerificationAsync(string email, string fullName, string verificationToken, CancellationToken cancellationToken = default);
    Task SendPasswordResetAsync(string email, string fullName, string resetToken, CancellationToken cancellationToken = default);
}
