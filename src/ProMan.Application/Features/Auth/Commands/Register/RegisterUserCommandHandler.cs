using MediatR;
using Microsoft.Extensions.Options;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Settings;
using ProMan.Application.Common.Models;
using ProMan.Application.Features.Auth.DTOs;
using ProMan.Domain.Entities;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Features.Auth.Commands.Register;

public class RegisterUserCommandHandler : IRequestHandler<RegisterUserCommand, UserDto>
{
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly SecuritySettings _securitySettings;

    public RegisterUserCommandHandler(
        IUserRepository userRepository,
        IUnitOfWork unitOfWork,
        IOptions<SecuritySettings> securitySettings)
    {
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
        _securitySettings = securitySettings.Value;
    }

    public async Task<UserDto> Handle(RegisterUserCommand request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        if (await _userRepository.ExistsWithEmailAsync(email, cancellationToken))
        {
            throw new ApiException(
                409,
                "An account with this email already exists",
                new[]
                {
                    new ApiErrorDetail
                    {
                        Field = "email",
                        Message = "An account with this email already exists"
                    }
                });
        }

        var user = new User
        {
            Id = Guid.NewGuid(),
            FullName = request.FullName.Trim(),
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password, _securitySettings.BcryptCostFactor),
            FailedLoginAttempts = 0,
            AccountLockedUntil = null
        };

        await _userRepository.AddAsync(user, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new UserDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            CreatedAt = user.CreatedAt
        };
    }
}
