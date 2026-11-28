using System.Security.Claims;
using ApiDemo.DTOs.Assistant;

namespace ApiDemo.Services;

public interface IAssistantService
{
    Task<ChatResponseDto> ChatAsync(ChatRequestDto request, ClaimsPrincipal userPrincipal);
}
