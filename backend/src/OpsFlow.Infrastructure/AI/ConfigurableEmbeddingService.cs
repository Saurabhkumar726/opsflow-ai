using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpsFlow.Application.Features.AI.Interfaces;

namespace OpsFlow.Infrastructure.AI;

public sealed class ConfigurableEmbeddingService : IEmbeddingService
{
    private const int LocalDimensions = 64;
    private readonly HttpClient _http;
    private readonly AiOptions _options;
    private readonly ILogger<ConfigurableEmbeddingService> _logger;

    public ConfigurableEmbeddingService(
        HttpClient http,
        IOptions<AiOptions> options,
        ILogger<ConfigurableEmbeddingService> logger)
    {
        _http = http;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<float[]> EmbedAsync(string text, CancellationToken cancellationToken = default)
    {
        if (!string.Equals(_options.Provider, "Heuristic", StringComparison.OrdinalIgnoreCase)
            && !string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            try
            {
                var embeddingEndpoint = _options.Endpoint.Replace("/chat/completions", "/embeddings", StringComparison.OrdinalIgnoreCase);
                using var msg = new HttpRequestMessage(HttpMethod.Post, embeddingEndpoint);
                msg.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);
                msg.Content = JsonContent.Create(new
                {
                    model = "text-embedding-3-small",
                    input = text
                });

                var response = await _http.SendAsync(msg, cancellationToken);
                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
                    var arr = json.GetProperty("data")[0].GetProperty("embedding");
                    return arr.EnumerateArray().Select(v => v.GetSingle()).ToArray();
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "External embedding request failed; falling back to local feature-hash embedding.");
            }
        }

        return ComputeLocalEmbedding(text);
    }

    public static float[] ComputeLocalEmbedding(string text)
    {
        var vec = new float[LocalDimensions];
        var tokens = text.ToLowerInvariant()
            .Split([' ', '\r', '\n', '\t', '.', ',', ':', ';', '-', '/', '(', ')'], StringSplitOptions.RemoveEmptyEntries);

        foreach (var token in tokens)
        {
            var hash = StringComparer.Ordinal.GetHashCode(token);
            var idx = Math.Abs(hash % LocalDimensions);
            vec[idx] += 1.0f;
        }

        var norm = MathF.Sqrt(vec.Sum(v => v * v));
        if (norm > 0f)
        {
            for (var i = 0; i < vec.Length; i++) vec[i] /= norm;
        }

        return vec;
    }
}
