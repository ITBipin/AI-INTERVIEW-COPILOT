using AIInterviewCopilot.Application.Common;
using AIInterviewCopilot.Application.Interfaces;
using AIInterviewCopilot.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace AIInterviewCopilot.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddSingleton<IInternalEventBus, InternalEventBus>();
        services.AddSingleton<IQuestionDetectionService, QuestionDetectionService>();
        services.AddScoped<IAnswerOrchestrationService, AnswerOrchestrationService>();
        return services;
    }
}
