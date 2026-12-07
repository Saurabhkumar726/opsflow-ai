using System.Diagnostics;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using FluentValidation;
using OpsFlow.Application.Common.Models;
using OpsFlow.Application.Features.Auth.DTOs;
using OpsFlow.Application.Features.Auth.Interfaces;

namespace OpsFlow.API.Endpoints;

public static class AuthEndpoints
{
    public static RouteGroupBuilder MapAuthEndpoints(this RouteGroupBuilder apiV1)
    {
        var group = apiV1.MapGroup("/auth").WithTags("Auth");

        group.MapPost("/register", async (
            RegisterRequest request,
            IValidator<RegisterRequest> validator,
            IAuthService authService,
            HttpContext http,
            CancellationToken ct) =>
        {
            var validation = await validator.ValidateAsync(request, ct);
            if (!validation.IsValid)
            {
                return ValidationProblem(validation, http);
            }

            var result = await authService.RegisterAsync(request, GetClientIp(http), ct);
            return ToHttpResult(result, http);
        });

        group.MapPost("/login", async (
            LoginRequest request,
            IValidator<LoginRequest> validator,
            IAuthService authService,
            HttpContext http,
            CancellationToken ct) =>
        {
            var validation = await validator.ValidateAsync(request, ct);
            if (!validation.IsValid)
            {
                return ValidationProblem(validation, http);
            }

            var result = await authService.LoginAsync(request, GetClientIp(http), ct);
            return ToHttpResult(result, http);
        });

        group.MapPost("/refresh", async (
            RefreshTokenRequest request,
            IValidator<RefreshTokenRequest> validator,
            IAuthService authService,
            HttpContext http,
            CancellationToken ct) =>
        {
            var validation = await validator.ValidateAsync(request, ct);
            if (!validation.IsValid)
            {
                return ValidationProblem(validation, http);
            }

            var result = await authService.RefreshAsync(request, GetClientIp(http), ct);
            return ToHttpResult(result, http);
        });

        group.MapPost("/logout", async (
            LogoutRequest request,
            IAuthService authService,
            HttpContext http,
            CancellationToken ct) =>
        {
            var result = await authService.LogoutAsync(request, ct);
            return ToHttpResult(result, http);
        });

        group.MapPost("/verify-email", async (
            VerifyEmailRequest request,
            IValidator<VerifyEmailRequest> validator,
            IAuthService authService,
            HttpContext http,
            CancellationToken ct) =>
        {
            var validation = await validator.ValidateAsync(request, ct);
            if (!validation.IsValid)
            {
                return ValidationProblem(validation, http);
            }

            var result = await authService.VerifyEmailAsync(request, ct);
            return ToHttpResult(result, http);
        });

        group.MapPost("/forgot-password", async (
            ForgotPasswordRequest request,
            IValidator<ForgotPasswordRequest> validator,
            IAuthService authService,
            HttpContext http,
            CancellationToken ct) =>
        {
            var validation = await validator.ValidateAsync(request, ct);
            if (!validation.IsValid)
            {
                return ValidationProblem(validation, http);
            }

            var result = await authService.ForgotPasswordAsync(request, ct);
            return ToHttpResult(result, http);
        });

        group.MapPost("/reset-password", async (
            ResetPasswordRequest request,
            IValidator<ResetPasswordRequest> validator,
            IAuthService authService,
            HttpContext http,
            CancellationToken ct) =>
        {
            var validation = await validator.ValidateAsync(request, ct);
            if (!validation.IsValid)
            {
                return ValidationProblem(validation, http);
            }

            var result = await authService.ResetPasswordAsync(request, ct);
            return ToHttpResult(result, http);
        });

        group.MapPost("/google", async (
            GoogleLoginRequest request,
            IValidator<GoogleLoginRequest> validator,
            IAuthService authService,
            HttpContext http,
            CancellationToken ct) =>
        {
            var validation = await validator.ValidateAsync(request, ct);
            if (!validation.IsValid)
            {
                return ValidationProblem(validation, http);
            }

            var result = await authService.GoogleLoginAsync(request, GetClientIp(http), ct);
            return ToHttpResult(result, http);
        });

        group.MapGet("/me", async (
            ClaimsPrincipal principal,
            IAuthService authService,
            HttpContext http,
            CancellationToken ct) =>
        {
            var sub = principal.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? principal.FindFirstValue(JwtRegisteredClaimNames.Sub);
            var org = principal.FindFirstValue("org_id");

            if (!Guid.TryParse(sub, out var userId) || !Guid.TryParse(org, out var orgId))
            {
                return Results.Unauthorized();
            }

            var result = await authService.GetCurrentUserAsync(userId, orgId, ct);
            return ToHttpResult(result, http);
        })
        .RequireAuthorization();

        return apiV1;
    }

    private static IResult ToHttpResult<T>(Result<T> result, HttpContext http)
    {
        if (result.Succeeded)
        {
            return result.StatusCode == 201
                ? Results.Created(string.Empty, result.Value)
                : Results.Ok(result.Value);
        }

        var traceId = Activity.Current?.Id ?? http.TraceIdentifier;
        var error = new ApiErrorResponse(
            Success: false,
            Message: result.ErrorMessage ?? "Request failed.",
            Code: result.ErrorCode ?? "REQUEST_FAILED",
            TraceId: traceId);

        return Results.Json(error, statusCode: result.StatusCode);
    }

    private static IResult ValidationProblem(FluentValidation.Results.ValidationResult validation, HttpContext http)
    {
        var traceId = Activity.Current?.Id ?? http.TraceIdentifier;
        var msg = string.Join(" ", validation.Errors.Select(e => e.ErrorMessage).Distinct());
        var error = new ApiErrorResponse(
            Success: false,
            Message: msg,
            Code: "VALIDATION_ERROR",
            TraceId: traceId);

        return Results.Json(error, statusCode: StatusCodes.Status400BadRequest);
    }

    private static string? GetClientIp(HttpContext http) =>
        http.Connection.RemoteIpAddress?.ToString();
}
