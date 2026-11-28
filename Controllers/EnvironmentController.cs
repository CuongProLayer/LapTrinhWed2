using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace APIdemo.Controllers;

[ApiController]
[Route("api/[controller]")]
[AllowAnonymous]
public class EnvironmentController : ControllerBase
{
    private readonly IWebHostEnvironment _environment;

    public EnvironmentController(IWebHostEnvironment environment)
    {
        _environment = environment;
    }

    /// <summary>
    /// API đọc cấu hình Environment và trả về tên môi trường đang chạy.
    /// </summary>
    [HttpGet]
    public IActionResult GetEnvironment()
    {
        return Ok(new
        {
            environment = _environment.EnvironmentName,
            environmentName = _environment.EnvironmentName,
            isDevelopment = _environment.IsDevelopment(),
            isProduction = _environment.IsProduction(),
            isStaging = _environment.IsStaging()
        });
    }
}

