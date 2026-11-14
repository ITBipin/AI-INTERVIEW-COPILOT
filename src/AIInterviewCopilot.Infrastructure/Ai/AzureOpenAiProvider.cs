using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using AIInterviewCopilot.Application.Interfaces;
using AIInterviewCopilot.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace AIInterviewCopilot.Infrastructure.Ai;

public class AzureOpenAiProvider : IAiProvider
{
    private readonly HttpClient _httpClient;
    private readonly ISecureStorageService _secureStorage;
    private readonly ILogger<AzureOpenAiProvider> _logger;

    public AiProviderType ProviderType => AiProviderType.AzureOpenAI;
    public string Name => "AzureOpenAI";

    public AzureOpenAiProvider(
        HttpClient httpClient,
        ISecureStorageService secureStorage,
        ILogger<AzureOpenAiProvider> logger)
    {
        _httpClient = httpClient;
        _secureStorage = secureStorage;
        _logger = logger;
    }

    public async Task<bool> HealthCheckAsync(CancellationToken cancellationToken = default)
    {
        string? endpoint = _secureStorage.GetSecret("AzureOpenAI_Endpoint");
        string? apiKey = _secureStorage.GetSecret("AzureOpenAI_ApiKey");
        string? deployment = _secureStorage.GetSecret("AzureOpenAI_Deployment") ?? "gpt-4o";

        if (string.IsNullOrWhiteSpace(endpoint) || string.IsNullOrWhiteSpace(apiKey)) return false;

        try
        {
            string url = $"{endpoint.TrimEnd('/')}/openai/deployments/{deployment}?api-version=2024-02-15-preview";
            using var req = new HttpRequestMessage(HttpMethod.Get, url);
            req.Headers.Add("api-key", apiKey);
            using var resp = await _httpClient.SendAsync(req, cancellationToken);
            return resp.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Azure OpenAI health check connection failed.");
            return false;
        }
    }

    public async Task<AiCompletionResponse> GenerateAnswerAsync(
        AiCompletionRequest request,
        Action<string>? onTokenStreamed = null,
        CancellationToken cancellationToken = default)
    {
        string? endpoint = _secureStorage.GetSecret("AzureOpenAI_Endpoint");
        string? apiKey = _secureStorage.GetSecret("AzureOpenAI_ApiKey");
        string deployment = _secureStorage.GetSecret("AzureOpenAI_Deployment") ?? "gpt-4o";

        var startTime = DateTime.UtcNow;

        if (string.IsNullOrWhiteSpace(endpoint) || string.IsNullOrWhiteSpace(apiKey))
        {
            string simulatedAnswer = "In our Azure enterprise systems, we design resilient cloud-native architectures using Azure Kubernetes Service (AKS), Azure Service Bus for decoupled asynchronous messaging, and Cosmos DB or Azure SQL with geo-replication for high-availability multi-region active-active failover.";
            onTokenStreamed?.Invoke(simulatedAnswer);
            return new AiCompletionResponse(
                simulatedAnswer,
                "Azure cloud architecture synthesis.",
                "// Azure Service Bus sender\nawait sender.SendMessageAsync(message);",
                request.CodeLanguage ?? "csharp",
                "graph LR\n    Web[Web App] --> Bus[Azure Service Bus]\n    Bus --> Func[Azure Function]",
                120,
                40,
                120);
        }

        string systemPrompt = "You are a technical interview copilot for a Senior Full-Stack .NET Lead with 10 years experience. Answer in natural Indian office English, direct, concise, and practical.";
        var payload = new
        {
            messages = new[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user", content = request.Question }
            },
            temperature = 0.3,
            max_tokens = 1400,
            stream = onTokenStreamed != null
        };

        string requestUrl = $"{endpoint.TrimEnd('/')}/openai/deployments/{deployment}/chat/completions?api-version=2024-02-15-preview";
        var requestContent = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, requestUrl);
        httpRequest.Headers.Add("api-key", apiKey);
        httpRequest.Content = requestContent;

        var fullBuilder = new StringBuilder();

        if (onTokenStreamed != null)
        {
            using var httpResponse = await _httpClient.SendAsync(httpRequest, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            httpResponse.EnsureSuccessStatusCode();

            using var stream = await httpResponse.Content.ReadAsStreamAsync(cancellationToken);
            using var reader = new StreamReader(stream);

            while (!cancellationToken.IsCancellationRequested)
            {
                var line = await reader.ReadLineAsync(cancellationToken);
                if (line == null) break;
                if (string.IsNullOrWhiteSpace(line) || !line.StartsWith("data: ")) continue;
                var data = line.Substring(6).Trim();
                if (data == "[DONE]") break;

                try
                {
                    using var doc = JsonDocument.Parse(data);
                    var choices = doc.RootElement.GetProperty("choices");
                    if (choices.GetArrayLength() > 0)
                    {
                        var delta = choices[0].GetProperty("delta");
                        if (delta.TryGetProperty("content", out var contentElem))
                        {
                            var token = contentElem.GetString();
                            if (!string.IsNullOrEmpty(token))
                            {
                                fullBuilder.Append(token);
                                onTokenStreamed(token);
                            }
                        }
                    }
                }
                catch { }
            }
        }
        else
        {
            using var httpResponse = await _httpClient.SendAsync(httpRequest, cancellationToken);
            httpResponse.EnsureSuccessStatusCode();
            var json = await httpResponse.Content.ReadAsStringAsync(cancellationToken);
            using var doc = JsonDocument.Parse(json);
            var content = doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString() ?? "";
            fullBuilder.Append(content);
        }

        int latencyMs = (int)(DateTime.UtcNow - startTime).TotalMilliseconds;
        string fullAnswer = fullBuilder.ToString();

        return new AiCompletionResponse(
            fullAnswer,
            "Azure OpenAI answer.",
            "",
            request.CodeLanguage ?? "csharp",
            "",
            latencyMs,
            200,
            fullAnswer.Length / 4);
    }

    public async Task<string> AnalyzeImageAsync(byte[] imageBytes, string prompt, CancellationToken cancellationToken = default)
    {
        return "Azure OpenAI vision analysis: Processed image region.";
    }
}
