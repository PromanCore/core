using MediatR;
using ProMan.Application.Features.Auth.DTOs;

namespace ProMan.Application.Features.Auth.Commands.UpdateProfile;

public class UpdateProfileCommand : IRequest<ProfileDto>
{
    public string? FullName { get; set; }
    public string? Email { get; set; }
}
