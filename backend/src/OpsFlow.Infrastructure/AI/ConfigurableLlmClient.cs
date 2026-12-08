using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpsFlow.Application.Features.AI.Interfaces;

namespace OpsFlow.Infrastructure.AI;

public sealed class ConfigurableLlmClient : ILlmClient
{
    private readonly HttpClient _http;
    private readonly AiOptions _options;
    private readonly ILogger<ConfigurableLlmClient> _logger;

    public ConfigurableLlmClient(
        HttpClient http,
        IOptions<AiOptions> options,
        ILogger<ConfigurableLlmClient> logger)
    {
        _http = http;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<LlmCompletionResult> CompleteAsync(
        LlmCompletionRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!string.Equals(_options.Provider, "Heuristic", StringComparison.OrdinalIgnoreCase)
            && !string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            try
            {
                using var msg = new HttpRequestMessage(HttpMethod.Post, _options.Endpoint);
                msg.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);
                msg.Content = JsonContent.Create(new
                {
                    model = _options.Model,
                    temperature = request.Temperature,
                    max_tokens = Math.Clamp(request.MaxTokens, 64, 2000),
                    messages = new[]
                    {
                        new { role = "system", content = request.SystemPrompt },
                        new { role = "user", content = request.UserPrompt }
                    }
                });

                using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                cts.CancelAfter(TimeSpan.FromSeconds(Math.Clamp(_options.TimeoutSeconds, 5, 120)));

                var response = await _http.SendAsync(msg, cts.Token);
                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadFromJsonAsync<JsonElement>(cts.Token);
                    var content = json.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString() ?? string.Empty;
                    var promptTokens = json.TryGetProperty("usage", out var usage) && usage.TryGetProperty("prompt_tokens", out var pt) ? pt.GetInt32() : 0;
                    var completionTokens = json.TryGetProperty("usage", out var usage2) && usage2.TryGetProperty("completion_tokens", out var ct) ? ct.GetInt32() : 0;
                    return new LlmCompletionResult(content, _options.Model, promptTokens, completionTokens);
                }

                _logger.LogWarning("External LLM provider returned {StatusCode}; falling back to heuristic completion.", response.StatusCode);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "External LLM request failed; falling back to heuristic completion.");
            }
        }

        return BuildHeuristicResponse(request);
    }

    private static LlmCompletionResult BuildHeuristicResponse(LlmCompletionRequest request)
    {
        var text = request.UserPrompt.ToLowerInvariant();
        string content;

        if (request.TaskType == "Triage")
        {
            var category = text.Contains("vpn") || text.Contains("network") || text.Contains("dns") ? "Network"
                : text.Contains("auth") || text.Contains("password") || text.Contains("mfa") || text.Contains("security") ? "Security"
                : text.Contains("laptop") || text.Contains("monitor") || text.Contains("hardware") ? "Hardware"
                : text.Contains("slow") || text.Contains("latency") || text.Contains("timeout") ? "Performance"
                : "General";

            var priority = text.Contains("outage") || text.Contains("down") || text.Contains("production") || text.Contains("critical") ? "Critical"
                : text.Contains("urgent") || text.Contains("blocked") || text.Contains("error") ? "High"
                : text.Contains("question") || text.Contains("request") ? "Low"
                : "Medium";

            var team = category is "Security" or "Performance" || priority == "Critical"
                ? "Platform Engineering"
                : "Service Desk L1";

            content = JsonSerializer.Serialize(new
            {
                suggestedCategory = category,
                suggestedPriority = priority,
                suggestedTeam = team,
                reasoning = $"Classified as {category} ({priority}) based on ticket keywords and impact signals.",
                confidence = 0.86
            });
        }
        else if (request.TaskType == "Summarize")
        {
            content = JsonSerializer.Serialize(new
            {
                summary = "Ticket captures an operational issue requiring structured triage and verification.",
                keyPoints = new[]
                {
                    "Initial requester report and category context recorded.",
                    "Check linked SLA target and recent activity updates."
                },
                nextRecommendedAction = "Confirm reproduction steps and assign to the owning engineering or service desk team."
            });
        }
        else
        {
            content =
                "Thank you for reporting this to OpsFlow Support. We have reviewed your ticket details and routed it to the appropriate specialist team. We will share an update as soon as our initial investigation is complete.";
        }

        return new LlmCompletionResult(
            content,
            "OpsFlow-Heuristic-v1",
            Math.Max(1, request.UserPrompt.Length / 4),
            Math.Max(1, content.Length / 4));
    }
}
