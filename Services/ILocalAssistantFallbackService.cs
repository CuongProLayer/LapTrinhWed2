using ApiDemo.DTOs.Assistant;

namespace ApiDemo.Services;

public interface ILocalAssistantFallbackService
{
    ChatResponseDto GenerateResponse(string userMessage, AssistantDataContext context);
}
