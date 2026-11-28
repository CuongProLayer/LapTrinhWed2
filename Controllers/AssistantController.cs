using ApiDemo.DTOs.Assistant;
using ApiDemo.DTOs.Common;
using ApiDemo.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace APIdemo.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class AssistantController : ControllerBase
{
    private readonly IAssistantService _assistantService;

    public AssistantController(IAssistantService assistantService)
    {
        _assistantService = assistantService;
    }

    /// <summary>
    /// Gửi câu hỏi tới Trợ lý HRM (tra cứu dữ liệu thật từ Database, hỗ trợ Hybrid AI + Local Fallback).
    /// </summary>
    [HttpPost("chat")]
    [EnableRateLimiting("ChatLimit")]
    public async Task<IActionResult> Chat([FromBody] ChatRequestDto request)
    {
        if (string.IsNullOrWhiteSpace(request.Message))
        {
            return BadRequest(ApiResponseFactory.Failure("Câu hỏi không được để trống."));
        }

        if (request.Message.Length > 500)
        {
            return BadRequest(ApiResponseFactory.Failure("Câu hỏi không được vượt quá 500 ký tự."));
        }

        var result = await _assistantService.ChatAsync(request, User);
        return Ok(ApiResponse<ChatResponseDto>.SuccessResult(result, "Phản hồi từ trợ lý thành công."));
    }
}
