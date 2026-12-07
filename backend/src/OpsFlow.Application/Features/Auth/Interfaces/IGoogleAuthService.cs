namespace OpsFlow.Application.Features.Auth.Interfaces;

public sealed record GoogleUserInfo(
    string Subject,
    string Email,
    string FullName,
    bool EmailVerified);

public interface IGoogleAuthService
{
    Task<GoogleUserInfo?> ValidateIdTokenAsync(string idToken, CancellationToken cancellationToken = default);
}
