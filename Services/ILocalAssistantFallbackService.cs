using ApiDemo.DTOs.Assistant;

namespace ApiDemo.Services;

public interface ILocalAssistantFallbackService
{
    Task<ChatResponseDto> GenerateResponseAsync(string userMessage, AssistantDataContext context);
    ChatResponseDto GenerateResponse(string userMessage, AssistantDataContext context);
}
