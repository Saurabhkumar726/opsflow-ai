using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OpsFlow.Application.Common.Interfaces;
using OpsFlow.Application.Features.Auth.DTOs;
using OpsFlow.Application.Features.Auth.Interfaces;
using OpsFlow.Domain.Entities;
using OpsFlow.Infrastructure.Auth;
using OpsFlow.Infrastructure.Persistence;
using OpsFlow.Infrastructure.Services;

namespace OpsFlow.UnitTests.Auth;

public sealed class AuthServiceTests
{
    private sealed class FakeClock : IDateTimeProvider
    {
        public DateTime UtcNow { get; set; } = new(2026, 12, 7, 0, 0, 0, DateTimeKind.Utc);
    }

    private sealed class FakeEmailService : IEmailService
    {
        public string? LastVerificationToken { get; private set; }
        public string? LastResetToken { get; private set; }

        public Task SendEmailVerificationAsync(string email, string fullName, string verificationToken, CancellationToken cancellationToken = default)
        {
            LastVerificationToken = verificationToken;
            return Task.CompletedTask;
        }

        public Task SendPasswordResetAsync(string email, string fullName, string resetToken, CancellationToken cancellationToken = default)
        {
            LastResetToken = resetToken;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeGoogleAuthService : IGoogleAuthService
    {
        public GoogleUserInfo? NextUser { get; set; }

        public Task<GoogleUserInfo?> ValidateIdTokenAsync(string idToken, CancellationToken cancellationToken = default) =>
            Task.FromResult(NextUser);
    }

    private static async Task<(AuthService Service, OpsFlowDbContext Db, FakeClock Clock, FakeEmailService Email, FakeGoogleAuthService Google)> CreateSutAsync()
    {
        var clock = new FakeClock();
        var options = new DbContextOptionsBuilder<OpsFlowDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var db = new OpsFlowDbContext(options, new CurrentTenantService(), clock);
        await OpsFlowDbContextSeed.SeedAsync(db);

        var jwt = new JwtTokenService(
            Options.Create(new JwtOptions
            {
                Issuer = "OpsFlow.API",
                Audience = "OpsFlow.Web",
                SigningKey = "Test-Signing-Key-With-At-Least-32-Chars-12345!",
                AccessTokenMinutes = 15,
                RefreshTokenDays = 7
            }),
            clock);

        var email = new FakeEmailService();
        var google = new FakeGoogleAuthService();
        var service = new AuthService(db, new PasswordHasher<User>(), jwt, email, google, clock);

        return (service, db, clock, email, google);
    }

    [Fact]
    public async Task RegisterAndVerifyEmail_AssignsEmployeeRoleAndVerifiesUser()
    {
        var (sut, _, _, email, _) = await CreateSutAsync();

        var reg = await sut.RegisterAsync(
            new RegisterRequest("opsflow-demo", "Alice Smith", "alice@opsflow.demo", "StrongPass!1"),
            "127.0.0.1");

        Assert.True(reg.Succeeded);
        Assert.NotNull(reg.Value);
        Assert.Contains("Employee", reg.Value.User.Roles);
        Assert.DoesNotContain("Super Admin", reg.Value.User.Roles);
        Assert.False(reg.Value.User.IsEmailVerified);
        Assert.NotNull(email.LastVerificationToken);

        var verify = await sut.VerifyEmailAsync(
            new VerifyEmailRequest("opsflow-demo", "alice@opsflow.demo", email.LastVerificationToken!));

        Assert.True(verify.Succeeded);
    }

    [Fact]
    public async Task Login_LocksAccountAfterFiveFailedAttempts()
    {
        var (sut, _, _, _, _) = await CreateSutAsync();
        await sut.RegisterAsync(
            new RegisterRequest("opsflow-demo", "Bob Jones", "bob@opsflow.demo", "StrongPass!1"),
            "127.0.0.1");

        for (var i = 0; i < 5; i++)
        {
            var fail = await sut.LoginAsync(
                new LoginRequest("opsflow-demo", "bob@opsflow.demo", "WrongPass!1"),
                "127.0.0.1");
            Assert.False(fail.Succeeded);
        }

        var locked = await sut.LoginAsync(
            new LoginRequest("opsflow-demo", "bob@opsflow.demo", "StrongPass!1"),
            "127.0.0.1");

        Assert.False(locked.Succeeded);
        Assert.Equal(423, locked.StatusCode);
        Assert.Equal("ACCOUNT_LOCKED", locked.ErrorCode);
    }

    [Fact]
    public async Task Refresh_RotatesTokenAndDetectsReuse()
    {
        var (sut, _, _, _, _) = await CreateSutAsync();
        var reg = await sut.RegisterAsync(
            new RegisterRequest("opsflow-demo", "Carol White", "carol@opsflow.demo", "StrongPass!1"),
            "127.0.0.1");

        var originalRefresh = reg.Value!.RefreshToken;

        var rotated = await sut.RefreshAsync(new RefreshTokenRequest(originalRefresh), "127.0.0.1");
        Assert.True(rotated.Succeeded);
        Assert.NotEqual(originalRefresh, rotated.Value!.RefreshToken);

        // Presenting the old (already rotated/revoked) refresh token triggers reuse detection
        var reuse = await sut.RefreshAsync(new RefreshTokenRequest(originalRefresh), "127.0.0.1");
        Assert.False(reuse.Succeeded);
        Assert.Equal("REFRESH_TOKEN_REUSED", reuse.ErrorCode);

        // And revokes the rotated token as well
        var afterReuse = await sut.RefreshAsync(new RefreshTokenRequest(rotated.Value.RefreshToken), "127.0.0.1");
        Assert.False(afterReuse.Succeeded);
    }

    [Fact]
    public async Task GoogleLogin_CreatesVerifiedEmployeeUser()
    {
        var (sut, _, _, _, google) = await CreateSutAsync();
        google.NextUser = new GoogleUserInfo("google-sub-123", "dana@opsflow.demo", "Dana Lee", true);

        var res = await sut.GoogleLoginAsync(new GoogleLoginRequest("opsflow-demo", "valid-id-token"), "127.0.0.1");

        Assert.True(res.Succeeded);
        Assert.True(res.Value!.User.IsEmailVerified);
        Assert.Contains("Employee", res.Value.User.Roles);
    }
}
