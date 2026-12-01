using System.Threading;
using System.Threading.Tasks;
using GymPlatform.Common.Responses;
using GymPlatform.Common.Security;
using Identity.Application.DTOs.Auth;
using Identity.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Identity.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ApiControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("admin-login")]
    [ProducesResponseType(typeof(ApiResponse<LoginResponseDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<LoginResponseDto>), 400)]
    [ProducesResponseType(typeof(ApiResponse<LoginResponseDto>), 401)]
    public async Task<IActionResult> Login([FromBody] LoginRequestDto request, CancellationToken cancellationToken)
    {
        var result = await _authService.LoginAsync(request, cancellationToken);
        return FromResult(result);
    }

    [HttpPost("gym-login")]
    [ProducesResponseType(typeof(ApiResponse<GymLoginResponseDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<GymLoginResponseDto>), 400)]
    [ProducesResponseType(typeof(ApiResponse<GymLoginResponseDto>), 401)]
    public async Task<IActionResult> GymLogin([FromBody] GymLoginRequestDto request, CancellationToken cancellationToken)
    {
        var result = await _authService.GymLoginAsync(request, cancellationToken);
        return FromResult(result);
    }

    [HttpPost("refresh")]
    [ProducesResponseType(typeof(ApiResponse<RefreshTokenResponseDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<RefreshTokenResponseDto>), 401)]
    public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequestDto request, CancellationToken cancellationToken)
    {
        var result = await _authService.RefreshTokenAsync(request, cancellationToken);
        return FromResult(result);
    }

    [Authorize]
    [HttpPost("change-password")]
    [ProducesResponseType(typeof(ApiResponse<object?>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object?>), 400)]
    [ProducesResponseType(typeof(ApiResponse<object?>), 401)]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequestDto request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var result = await _authService.ChangePasswordAsync(userId, request, cancellationToken);
        return FromResult(result);
    }
}
