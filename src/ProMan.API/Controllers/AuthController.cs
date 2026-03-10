using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProMan.Application.Common.Models;
using ProMan.Application.Features.Auth.Commands.DeleteAccount;
using ProMan.Application.Features.Auth.Commands.Login;
using ProMan.Application.Features.Auth.Commands.Logout;
using ProMan.Application.Features.Auth.Commands.ChangePassword;
using ProMan.Application.Features.Auth.Commands.RefreshToken;
using ProMan.Application.Features.Auth.Commands.RequestPasswordReset;
using ProMan.Application.Features.Auth.Commands.Register;
using ProMan.Application.Features.Auth.Commands.ResetPassword;
using ProMan.Application.Features.Auth.Commands.UpdateProfile;
using ProMan.Application.Features.Auth.DTOs;
using ProMan.Application.Features.Auth.Queries.GetProfile;

namespace ProMan.API.Controllers;

[Route("api/auth")]
public class AuthController : BaseApiController
{
    [HttpPost("register")]
    [ProducesResponseType(typeof(ApiResponse<UserDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<UserDto>>> Register([FromBody] RegisterUserCommand command)
    {
        var result = await Mediator.Send(command);
        return CreatedResponse(result);
    }

    [HttpPost("login")]
    [ProducesResponseType(typeof(ApiResponse<LoginResponseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<LoginResponseDto>>> Login([FromBody] LoginCommand command)
    {
        var result = await Mediator.Send(command);
        return OkResponse(result);
    }

    [HttpPost("refresh")]
    [ProducesResponseType(typeof(ApiResponse<RefreshTokenResponseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<RefreshTokenResponseDto>>> Refresh([FromBody] RefreshTokenCommand command)
    {
        var result = await Mediator.Send(command);
        return OkResponse(result);
    }

    [Authorize]
    [HttpGet("profile")]
    [ProducesResponseType(typeof(ApiResponse<ProfileDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<ProfileDto>>> GetProfile()
    {
        var result = await Mediator.Send(new GetProfileQuery());
        return OkResponse(result);
    }

    [Authorize]
    [HttpPut("profile")]
    [ProducesResponseType(typeof(ApiResponse<ProfileDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<ProfileDto>>> UpdateProfile([FromBody] UpdateProfileCommand command)
    {
        var result = await Mediator.Send(command);
        return OkResponse(result);
    }

    [Authorize]
    [HttpPut("change-password")]
    [ProducesResponseType(typeof(ApiResponse<MessageResponseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<MessageResponseDto>>> ChangePassword(
        [FromBody] ChangePasswordCommand command)
    {
        var result = await Mediator.Send(command);
        return OkResponse(result);
    }

    [HttpPost("forgot-password")]
    [ProducesResponseType(typeof(ApiResponse<MessageResponseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<MessageResponseDto>>> ForgotPassword(
        [FromBody] RequestPasswordResetCommand command)
    {
        var result = await Mediator.Send(command);
        return OkResponse(result);
    }

    [HttpPost("reset-password")]
    [ProducesResponseType(typeof(ApiResponse<MessageResponseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<MessageResponseDto>>> ResetPassword([FromBody] ResetPasswordCommand command)
    {
        var result = await Mediator.Send(command);
        return OkResponse(result);
    }

    [Authorize]
    [HttpPost("logout")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<object>>> Logout([FromBody] LogoutCommand command)
    {
        await Mediator.Send(command);
        return OkResponse<object>(new { message = "Logged out successfully" });
    }

    [Authorize]
    [HttpDelete("account")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<object>>> DeleteAccount([FromBody] DeleteAccountCommand command)
    {
        await Mediator.Send(command);
        return OkResponse<object>(new { message = "Your account and all associated data have been permanently deleted" });
    }
}
// Auth controller endpoints
