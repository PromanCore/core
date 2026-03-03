using MediatR;
using ProMan.Application.Features.Auth.DTOs;

namespace ProMan.Application.Features.Auth.Commands.ResetPassword;

public class ResetPasswordCommand : IRequest<MessageResponseDto>
{
    public string ResetToken { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
    public string ConfirmNewPassword { get; set; } = string.Empty;
}
