using System.IO;
using System.Net.Http;
using AIInterviewCopilot.Application.Interfaces;
using AIInterviewCopilot.Domain.Enums;
using AIInterviewCopilot.Infrastructure.Ai;
using AIInterviewCopilot.Infrastructure.Security;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AIInterviewCopilot.Infrastructure.Tests;

public class AiProviderTests
{
    [Fact]
    public async Task OpenAiProvider_WhenNoKeyConfigured_ProvidesIntelligentOfflineResponse()
    {
        var secureStorage = new DpapiSecureStorageService(Path.Combine(Path.GetTempPath(), "TestVault_" + Guid.NewGuid().ToString("N")));
        using var httpClient = new HttpClient();
        var provider = new OpenAiProvider(httpClient, secureStorage, NullLogger<OpenAiProvider>.Instance);

        var streamedTokens = new List<string>();
        var request = new AiCompletionRequest(
            Question: "Can you explain CQRS in your Musafir project?",
            Mode: AnswerMode.Technical,
            Length: AnswerLength.Medium,
            Tone: AnswerTone.NaturalIndianEnglish);

        var response = await provider.GenerateAnswerAsync(request, token => streamedTokens.Add(token));

        Assert.NotNull(response);
        Assert.NotEmpty(response.FullAnswer);
        Assert.Contains("CQRS", response.FullAnswer);
        Assert.NotEmpty(streamedTokens);
    }

    [Fact]
    public async Task AzureOpenAiProvider_WhenNoKeyConfigured_ProvidesResilientFallback()
    {
        var secureStorage = new DpapiSecureStorageService(Path.Combine(Path.GetTempPath(), "TestVault_" + Guid.NewGuid().ToString("N")));
        using var httpClient = new HttpClient();
        var provider = new AzureOpenAiProvider(httpClient, secureStorage, NullLogger<AzureOpenAiProvider>.Instance);

        var request = new AiCompletionRequest(
            Question: "What is your approach to microservices on Azure?",
            Mode: AnswerMode.Scenario);

        var response = await provider.GenerateAnswerAsync(request);

        Assert.NotNull(response);
        Assert.NotEmpty(response.FullAnswer);
        Assert.Contains("Azure", response.FullAnswer);
    }
}
