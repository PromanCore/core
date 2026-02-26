using MediatR;
using ProMan.Application.Features.Auth.DTOs;

namespace ProMan.Application.Features.Auth.Queries.GetProfile;

public class GetProfileQuery : IRequest<ProfileDto>
{
}
