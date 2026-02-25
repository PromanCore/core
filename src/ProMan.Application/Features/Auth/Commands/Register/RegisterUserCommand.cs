using MediatR;
using ProMan.Application.Features.Auth.DTOs;

namespace ProMan.Application.Features.Auth.Commands.Register;

public class RegisterUserCommand : IRequest<UserDto>
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string ConfirmPassword { get; set; } = string.Empty;
}
