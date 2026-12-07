using System.Text.Json;
using Microsoft.Extensions.Configuration;
using OpsFlow.Application.Features.Auth.Interfaces;

namespace OpsFlow.Infrastructure.Auth;

public sealed class GoogleAuthService : IGoogleAuthService
{
    private readonly HttpClient _httpClient;
    private readonly string? _clientId;

    public GoogleAuthService(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _clientId = configuration["GoogleAuth:ClientId"];
    }

    public async Task<GoogleUserInfo?> ValidateIdTokenAsync(string idToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(idToken))
        {
            return null;
        }

        using var response = await _httpClient.GetAsync(
            $"https://oauth2.googleapis.com/tokeninfo?id_token={Uri.EscapeDataString(idToken)}",
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        var root = doc.RootElement;

        var aud = root.TryGetProperty("aud", out var audEl) ? audEl.GetString() : null;
        if (!string.IsNullOrWhiteSpace(_clientId) && !string.Equals(aud, _clientId, StringComparison.Ordinal))
        {
            return null;
        }

        var sub = root.TryGetProperty("sub", out var subEl) ? subEl.GetString() : null;
        var email = root.TryGetProperty("email", out var emailEl) ? emailEl.GetString() : null;
        var name = root.TryGetProperty("name", out var nameEl) ? nameEl.GetString() : email;
        var verifiedStr = root.TryGetProperty("email_verified", out var verEl) ? verEl.GetString() : "false";

        if (string.IsNullOrWhiteSpace(sub) || string.IsNullOrWhiteSpace(email))
        {
            return null;
        }

        return new GoogleUserInfo(
            Subject: sub,
            Email: email,
            FullName: name ?? email,
            EmailVerified: string.Equals(verifiedStr, "true", StringComparison.OrdinalIgnoreCase));
    }
}
