using LabDesk.Application.DTOs.Auth;
using LabDesk.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LabDesk.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        try
        {
            var result = await _authService.RegisterAsync(request);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        try
        {
            var result = await _authService.LoginAsync(request);
            return Ok(result);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
    }

    // Các API dùng để test phân quyền (sai vai trò sẽ tự động trả về 403 Forbidden)
    [HttpGet("test-reporter")]
    [Authorize(Roles = "Reporter")]
    public IActionResult TestReporter() => Ok(new { message = "Xin chào Reporter!" });

    [HttpGet("test-technician")]
    [Authorize(Roles = "Technician")]
    public IActionResult TestTechnician() => Ok(new { message = "Xin chào Technician!" });

    [HttpGet("test-admin")]
    [Authorize(Roles = "Admin")]
    public IActionResult TestAdmin() => Ok(new { message = "Xin chào Admin!" });
}
