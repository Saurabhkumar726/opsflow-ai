namespace OpsFlow.Application.Features.Auth.DTOs;

public sealed record RegisterRequest(
    string OrganizationSlug,
    string FullName,
    string Email,
    string Password);

public sealed record LoginRequest(
    string OrganizationSlug,
    string Email,
    string Password);

public sealed record RefreshTokenRequest(string RefreshToken);

public sealed record LogoutRequest(string RefreshToken);

public sealed record VerifyEmailRequest(
    string OrganizationSlug,
    string Email,
    string Token);

public sealed record ForgotPasswordRequest(
    string OrganizationSlug,
    string Email);

public sealed record ResetPasswordRequest(
    string OrganizationSlug,
    string Email,
    string Token,
    string NewPassword);

public sealed record GoogleLoginRequest(
    string OrganizationSlug,
    string IdToken);

public sealed record UserProfileDto(
    Guid Id,
    Guid OrganizationId,
    string Email,
    string FullName,
    bool IsEmailVerified,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permissions);

public sealed record AuthResponse(
    string AccessToken,
    DateTime AccessTokenExpiresAtUtc,
    string RefreshToken,
    DateTime RefreshTokenExpiresAtUtc,
    UserProfileDto User);

public sealed record MessageResponse(string Message);
