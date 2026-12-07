using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OpsFlow.Application.Common.Interfaces;
using OpsFlow.Application.Common.Models;
using OpsFlow.Application.Features.Auth.DTOs;
using OpsFlow.Application.Features.Auth.Interfaces;
using OpsFlow.Domain.Entities;
using OpsFlow.Infrastructure.Persistence;

namespace OpsFlow.Infrastructure.Auth;

public sealed class AuthService : IAuthService
{
    private const int MaxFailedAttempts = 5;
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    private readonly OpsFlowDbContext _db;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly IJwtTokenService _jwtService;
    private readonly IEmailService _emailService;
    private readonly IGoogleAuthService _googleAuthService;
    private readonly IDateTimeProvider _clock;

    public AuthService(
        OpsFlowDbContext db,
        IPasswordHasher<User> passwordHasher,
        IJwtTokenService jwtService,
        IEmailService emailService,
        IGoogleAuthService googleAuthService,
        IDateTimeProvider clock)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _jwtService = jwtService;
        _emailService = emailService;
        _googleAuthService = googleAuthService;
        _clock = clock;
    }

    public async Task<Result<AuthResponse>> RegisterAsync(
        RegisterRequest request,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var org = await _db.Organizations.IgnoreQueryFilters()
            .FirstOrDefaultAsync(o => o.Slug == request.OrganizationSlug && !o.IsDeleted && o.IsActive, cancellationToken);

        if (org is null)
        {
            return Result<AuthResponse>.Failure("Organization not found or inactive.", "ORG_NOT_FOUND", 404);
        }

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var exists = await _db.Users.IgnoreQueryFilters()
            .AnyAsync(u => u.OrganizationId == org.Id && u.Email == normalizedEmail && !u.IsDeleted, cancellationToken);

        if (exists)
        {
            return Result<AuthResponse>.Failure("An account with this email already exists.", "EMAIL_EXISTS", 409);
        }

        // Public registration always assigns Employee role (never Admin).
        var employeeRole = await _db.Roles.IgnoreQueryFilters()
            .FirstOrDefaultAsync(r => r.OrganizationId == null && r.Name == "Employee" && !r.IsDeleted, cancellationToken);

        if (employeeRole is null)
        {
            return Result<AuthResponse>.Failure("Default Employee role is not configured.", "ROLE_NOT_FOUND", 500);
        }

        var verificationPlain = GenerateUrlSafeToken();
        var user = new User
        {
            OrganizationId = org.Id,
            Email = normalizedEmail,
            FullName = request.FullName.Trim(),
            IsEmailVerified = false,
            EmailVerificationTokenHash = _jwtService.HashToken(verificationPlain),
            EmailVerificationExpiresAtUtc = _clock.UtcNow.AddHours(24),
            IsActive = true
        };
        user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);

        _db.Users.Add(user);
        _db.UserRoles.Add(new UserRole
        {
            OrganizationId = org.Id,
            UserId = user.Id,
            RoleId = employeeRole.Id
        });

        _db.AuditLogs.Add(new AuditLog
        {
            OrganizationId = org.Id,
            ActorUserId = user.Id,
            Action = "UserRegistered",
            EntityType = nameof(User),
            EntityId = user.Id.ToString(),
            IpAddress = ipAddress
        });

        await _db.SaveChangesAsync(cancellationToken);

        var auth = await IssueTokensAsync(user, ipAddress, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);

        await _emailService.SendEmailVerificationAsync(user.Email, user.FullName, verificationPlain, cancellationToken);

        return Result<AuthResponse>.Success(auth, 201);
    }

    public async Task<Result<AuthResponse>> LoginAsync(
        LoginRequest request,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var org = await _db.Organizations.IgnoreQueryFilters()
            .FirstOrDefaultAsync(o => o.Slug == request.OrganizationSlug && !o.IsDeleted && o.IsActive, cancellationToken);

        if (org is null)
        {
            return Result<AuthResponse>.Failure("Invalid credentials.", "INVALID_CREDENTIALS", 401);
        }

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.OrganizationId == org.Id && u.Email == normalizedEmail && !u.IsDeleted, cancellationToken);

        if (user is null || !user.IsActive)
        {
            return Result<AuthResponse>.Failure("Invalid credentials.", "INVALID_CREDENTIALS", 401);
        }

        var now = _clock.UtcNow;
        if (user.LockoutEndUtc.HasValue && user.LockoutEndUtc.Value > now)
        {
            return Result<AuthResponse>.Failure("Account is temporarily locked due to failed login attempts.", "ACCOUNT_LOCKED", 423);
        }

        var verify = string.IsNullOrEmpty(user.PasswordHash)
            ? PasswordVerificationResult.Failed
            : _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);

        if (verify == PasswordVerificationResult.Failed)
        {
            user.FailedLoginCount++;
            if (user.FailedLoginCount >= MaxFailedAttempts)
            {
                user.LockoutEndUtc = now.Add(LockoutDuration);
            }
            await _db.SaveChangesAsync(cancellationToken);
            return Result<AuthResponse>.Failure("Invalid credentials.", "INVALID_CREDENTIALS", 401);
        }

        user.FailedLoginCount = 0;
        user.LockoutEndUtc = null;
        user.LastLoginAtUtc = now;

        _db.AuditLogs.Add(new AuditLog
        {
            OrganizationId = org.Id,
            ActorUserId = user.Id,
            Action = "UserLoggedIn",
            EntityType = nameof(User),
            EntityId = user.Id.ToString(),
            IpAddress = ipAddress
        });

        var auth = await IssueTokensAsync(user, ipAddress, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);

        return Result<AuthResponse>.Success(auth);
    }

    public async Task<Result<AuthResponse>> RefreshAsync(
        RefreshTokenRequest request,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var tokenHash = _jwtService.HashToken(request.RefreshToken);
        var existing = await _db.RefreshTokens.IgnoreQueryFilters()
            .Include(rt => rt.User)
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash && !rt.IsDeleted, cancellationToken);

        if (existing is null || existing.User is null || !existing.User.IsActive)
        {
            return Result<AuthResponse>.Failure("Invalid refresh token.", "INVALID_REFRESH_TOKEN", 401);
        }

        // Reuse detection: if a revoked token is presented again, revoke all active tokens for this user.
        if (existing.RevokedAtUtc.HasValue)
        {
            await RevokeAllUserTokensAsync(existing.UserId, cancellationToken);
            await _db.SaveChangesAsync(cancellationToken);
            return Result<AuthResponse>.Failure("Refresh token reuse detected. Please sign in again.", "REFRESH_TOKEN_REUSED", 401);
        }

        if (existing.ExpiresAtUtc <= _clock.UtcNow)
        {
            return Result<AuthResponse>.Failure("Refresh token expired.", "REFRESH_TOKEN_EXPIRED", 401);
        }

        var (newPlain, newHash, newExpires) = _jwtService.GenerateRefreshToken();
        existing.RevokedAtUtc = _clock.UtcNow;
        existing.ReplacedByTokenHash = newHash;

        _db.RefreshTokens.Add(new RefreshToken
        {
            OrganizationId = existing.OrganizationId,
            UserId = existing.UserId,
            TokenHash = newHash,
            ExpiresAtUtc = newExpires,
            CreatedByIp = ipAddress
        });

        var (roles, permissions) = await LoadRolesAndPermissionsAsync(existing.UserId, cancellationToken);
        var (accessToken, accessExpires) = _jwtService.GenerateAccessToken(existing.User, roles, permissions);

        await _db.SaveChangesAsync(cancellationToken);

        return Result<AuthResponse>.Success(new AuthResponse(
            accessToken,
            accessExpires,
            newPlain,
            newExpires,
            ToUserProfile(existing.User, roles, permissions)));
    }

    public async Task<Result<MessageResponse>> LogoutAsync(
        LogoutRequest request,
        CancellationToken cancellationToken = default)
    {
        var tokenHash = _jwtService.HashToken(request.RefreshToken);
        var existing = await _db.RefreshTokens.IgnoreQueryFilters()
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash && !rt.IsDeleted, cancellationToken);

        if (existing is not null && !existing.RevokedAtUtc.HasValue)
        {
            existing.RevokedAtUtc = _clock.UtcNow;
            await _db.SaveChangesAsync(cancellationToken);
        }

        return Result<MessageResponse>.Success(new MessageResponse("Logged out successfully."));
    }

    public async Task<Result<MessageResponse>> VerifyEmailAsync(
        VerifyEmailRequest request,
        CancellationToken cancellationToken = default)
    {
        var org = await _db.Organizations.IgnoreQueryFilters()
            .FirstOrDefaultAsync(o => o.Slug == request.OrganizationSlug && !o.IsDeleted, cancellationToken);

        if (org is null)
        {
            return Result<MessageResponse>.Failure("Invalid verification request.", "INVALID_VERIFICATION", 400);
        }

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.OrganizationId == org.Id && u.Email == normalizedEmail && !u.IsDeleted, cancellationToken);

        var tokenHash = _jwtService.HashToken(request.Token);
        if (user is null
            || user.EmailVerificationTokenHash != tokenHash
            || !user.EmailVerificationExpiresAtUtc.HasValue
            || user.EmailVerificationExpiresAtUtc.Value <= _clock.UtcNow)
        {
            return Result<MessageResponse>.Failure("Invalid or expired verification token.", "INVALID_VERIFICATION_TOKEN", 400);
        }

        user.IsEmailVerified = true;
        user.EmailVerificationTokenHash = null;
        user.EmailVerificationExpiresAtUtc = null;

        await _db.SaveChangesAsync(cancellationToken);
        return Result<MessageResponse>.Success(new MessageResponse("Email verified successfully."));
    }

    public async Task<Result<MessageResponse>> ForgotPasswordAsync(
        ForgotPasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        const string genericMsg = "If an account exists for that email, password reset instructions have been sent.";

        var org = await _db.Organizations.IgnoreQueryFilters()
            .FirstOrDefaultAsync(o => o.Slug == request.OrganizationSlug && !o.IsDeleted && o.IsActive, cancellationToken);

        if (org is null)
        {
            return Result<MessageResponse>.Success(new MessageResponse(genericMsg));
        }

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.OrganizationId == org.Id && u.Email == normalizedEmail && !u.IsDeleted && u.IsActive, cancellationToken);

        if (user is not null)
        {
            var resetPlain = GenerateUrlSafeToken();
            user.PasswordResetTokenHash = _jwtService.HashToken(resetPlain);
            user.PasswordResetExpiresAtUtc = _clock.UtcNow.AddMinutes(30);
            await _db.SaveChangesAsync(cancellationToken);
            await _emailService.SendPasswordResetAsync(user.Email, user.FullName, resetPlain, cancellationToken);
        }

        return Result<MessageResponse>.Success(new MessageResponse(genericMsg));
    }

    public async Task<Result<MessageResponse>> ResetPasswordAsync(
        ResetPasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        var org = await _db.Organizations.IgnoreQueryFilters()
            .FirstOrDefaultAsync(o => o.Slug == request.OrganizationSlug && !o.IsDeleted && o.IsActive, cancellationToken);

        if (org is null)
        {
            return Result<MessageResponse>.Failure("Invalid or expired reset token.", "INVALID_RESET_TOKEN", 400);
        }

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.OrganizationId == org.Id && u.Email == normalizedEmail && !u.IsDeleted && u.IsActive, cancellationToken);

        var tokenHash = _jwtService.HashToken(request.Token);
        if (user is null
            || user.PasswordResetTokenHash != tokenHash
            || !user.PasswordResetExpiresAtUtc.HasValue
            || user.PasswordResetExpiresAtUtc.Value <= _clock.UtcNow)
        {
            return Result<MessageResponse>.Failure("Invalid or expired reset token.", "INVALID_RESET_TOKEN", 400);
        }

        user.PasswordHash = _passwordHasher.HashPassword(user, request.NewPassword);
        user.PasswordResetTokenHash = null;
        user.PasswordResetExpiresAtUtc = null;
        user.FailedLoginCount = 0;
        user.LockoutEndUtc = null;

        await RevokeAllUserTokensAsync(user.Id, cancellationToken);

        _db.AuditLogs.Add(new AuditLog
        {
            OrganizationId = org.Id,
            ActorUserId = user.Id,
            Action = "PasswordReset",
            EntityType = nameof(User),
            EntityId = user.Id.ToString()
        });

        await _db.SaveChangesAsync(cancellationToken);
        return Result<MessageResponse>.Success(new MessageResponse("Password reset successfully."));
    }

    public async Task<Result<AuthResponse>> GoogleLoginAsync(
        GoogleLoginRequest request,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var googleUser = await _googleAuthService.ValidateIdTokenAsync(request.IdToken, cancellationToken);
        if (googleUser is null || !googleUser.EmailVerified)
        {
            return Result<AuthResponse>.Failure("Invalid or unverified Google token.", "INVALID_GOOGLE_TOKEN", 401);
        }

        var org = await _db.Organizations.IgnoreQueryFilters()
            .FirstOrDefaultAsync(o => o.Slug == request.OrganizationSlug && !o.IsDeleted && o.IsActive, cancellationToken);

        if (org is null)
        {
            return Result<AuthResponse>.Failure("Organization not found or inactive.", "ORG_NOT_FOUND", 404);
        }

        var normalizedEmail = googleUser.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.OrganizationId == org.Id && u.Email == normalizedEmail && !u.IsDeleted, cancellationToken);

        if (user is null)
        {
            var employeeRole = await _db.Roles.IgnoreQueryFilters()
                .FirstOrDefaultAsync(r => r.OrganizationId == null && r.Name == "Employee" && !r.IsDeleted, cancellationToken);

            if (employeeRole is null)
            {
                return Result<AuthResponse>.Failure("Default Employee role is not configured.", "ROLE_NOT_FOUND", 500);
            }

            user = new User
            {
                OrganizationId = org.Id,
                Email = normalizedEmail,
                FullName = googleUser.FullName,
                IsEmailVerified = true,
                ExternalProvider = "Google",
                ExternalProviderId = googleUser.Subject,
                IsActive = true
            };

            _db.Users.Add(user);
            _db.UserRoles.Add(new UserRole
            {
                OrganizationId = org.Id,
                UserId = user.Id,
                RoleId = employeeRole.Id
            });
        }
        else if (!user.IsActive)
        {
            return Result<AuthResponse>.Failure("Account is disabled.", "ACCOUNT_DISABLED", 403);
        }
        else
        {
            user.ExternalProvider ??= "Google";
            user.ExternalProviderId ??= googleUser.Subject;
            user.IsEmailVerified = true;
            user.LastLoginAtUtc = _clock.UtcNow;
        }

        await _db.SaveChangesAsync(cancellationToken);

        var auth = await IssueTokensAsync(user, ipAddress, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);

        return Result<AuthResponse>.Success(auth);
    }

    public async Task<Result<UserProfileDto>> GetCurrentUserAsync(
        Guid userId,
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        var user = await _db.Users.IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.Id == userId && u.OrganizationId == organizationId && !u.IsDeleted && u.IsActive, cancellationToken);

        if (user is null)
        {
            return Result<UserProfileDto>.Failure("User not found.", "USER_NOT_FOUND", 404);
        }

        var (roles, permissions) = await LoadRolesAndPermissionsAsync(user.Id, cancellationToken);
        return Result<UserProfileDto>.Success(ToUserProfile(user, roles, permissions));
    }

    private async Task<AuthResponse> IssueTokensAsync(
        User user,
        string? ipAddress,
        CancellationToken cancellationToken)
    {
        var (roles, permissions) = await LoadRolesAndPermissionsAsync(user.Id, cancellationToken);
        var (accessToken, accessExpires) = _jwtService.GenerateAccessToken(user, roles, permissions);
        var (refreshPlain, refreshHash, refreshExpires) = _jwtService.GenerateRefreshToken();

        _db.RefreshTokens.Add(new RefreshToken
        {
            OrganizationId = user.OrganizationId,
            UserId = user.Id,
            TokenHash = refreshHash,
            ExpiresAtUtc = refreshExpires,
            CreatedByIp = ipAddress
        });

        return new AuthResponse(
            accessToken,
            accessExpires,
            refreshPlain,
            refreshExpires,
            ToUserProfile(user, roles, permissions));
    }

    private async Task<(IReadOnlyList<string> Roles, IReadOnlyList<string> Permissions)> LoadRolesAndPermissionsAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var roles = await _db.UserRoles.IgnoreQueryFilters()
            .Where(ur => ur.UserId == userId && !ur.IsDeleted)
            .Join(_db.Roles.IgnoreQueryFilters().Where(r => !r.IsDeleted),
                ur => ur.RoleId,
                r => r.Id,
                (ur, r) => new { r.Id, r.Name })
            .ToListAsync(cancellationToken);

        var roleIds = roles.Select(r => r.Id).ToList();
        var roleNames = roles.Select(r => r.Name).Distinct().ToList();

        var permissions = await _db.RolePermissions.IgnoreQueryFilters()
            .Where(rp => roleIds.Contains(rp.RoleId) && !rp.IsDeleted)
            .Join(_db.Permissions.IgnoreQueryFilters().Where(p => !p.IsDeleted),
                rp => rp.PermissionId,
                p => p.Id,
                (rp, p) => p.Code)
            .Distinct()
            .ToListAsync(cancellationToken);

        return (roleNames, permissions);
    }

    private async Task RevokeAllUserTokensAsync(Guid userId, CancellationToken cancellationToken)
    {
        var activeTokens = await _db.RefreshTokens.IgnoreQueryFilters()
            .Where(rt => rt.UserId == userId && rt.RevokedAtUtc == null && !rt.IsDeleted)
            .ToListAsync(cancellationToken);

        var now = _clock.UtcNow;
        foreach (var token in activeTokens)
        {
            token.RevokedAtUtc = now;
        }
    }

    private static UserProfileDto ToUserProfile(
        User user,
        IReadOnlyList<string> roles,
        IReadOnlyList<string> permissions) =>
        new(user.Id, user.OrganizationId, user.Email, user.FullName, user.IsEmailVerified, roles, permissions);

    private static string GenerateUrlSafeToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        return Convert.ToBase64String(bytes).Replace("+", "-").Replace("/", "_").TrimEnd('=');
    }
}
