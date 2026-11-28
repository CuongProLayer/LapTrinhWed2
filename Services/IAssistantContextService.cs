using System.Security.Claims;
using ApiDemo.DTOs.Assistant;

namespace ApiDemo.Services;

public interface IAssistantContextService
{
    Task<AssistantDataContext> GetContextForUserAsync(ClaimsPrincipal userPrincipal, int? year = null);
}
