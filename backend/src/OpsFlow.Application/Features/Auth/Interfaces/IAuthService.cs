using OpsFlow.Application.Common.Models;
using OpsFlow.Application.Features.Auth.DTOs;

namespace OpsFlow.Application.Features.Auth.Interfaces;

public interface IAuthService
{
    Task<Result<AuthResponse>> RegisterAsync(RegisterRequest request, string? ipAddress, CancellationToken cancellationToken = default);
    Task<Result<AuthResponse>> LoginAsync(LoginRequest request, string? ipAddress, CancellationToken cancellationToken = default);
    Task<Result<AuthResponse>> RefreshAsync(RefreshTokenRequest request, string? ipAddress, CancellationToken cancellationToken = default);
    Task<Result<MessageResponse>> LogoutAsync(LogoutRequest request, CancellationToken cancellationToken = default);
    Task<Result<MessageResponse>> VerifyEmailAsync(VerifyEmailRequest request, CancellationToken cancellationToken = default);
    Task<Result<MessageResponse>> ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default);
    Task<Result<MessageResponse>> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default);
    Task<Result<AuthResponse>> GoogleLoginAsync(GoogleLoginRequest request, string? ipAddress, CancellationToken cancellationToken = default);
    Task<Result<UserProfileDto>> GetCurrentUserAsync(Guid userId, Guid organizationId, CancellationToken cancellationToken = default);
}
