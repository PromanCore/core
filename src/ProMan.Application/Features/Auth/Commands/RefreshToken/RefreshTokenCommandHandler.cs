using MediatR;
using Microsoft.Extensions.Options;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Common.Settings;
using ProMan.Application.Features.Auth.DTOs;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Features.Auth.Commands.RefreshToken;

public class RefreshTokenCommandHandler : IRequestHandler<RefreshTokenCommand, RefreshTokenResponseDto>
{
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly JwtSettings _jwtSettings;

    public RefreshTokenCommandHandler(
        IRefreshTokenRepository refreshTokenRepository,
        IUserRepository userRepository,
        IUnitOfWork unitOfWork,
        IJwtTokenService jwtTokenService,
        IOptions<JwtSettings> jwtSettings)
    {
        _refreshTokenRepository = refreshTokenRepository;
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
        _jwtTokenService = jwtTokenService;
        _jwtSettings = jwtSettings.Value;
    }

    public async Task<RefreshTokenResponseDto> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        // Find the refresh token
        var existingToken = await _refreshTokenRepository.FindByTokenValueAsync(request.RefreshToken, cancellationToken);

        if (existingToken is null)
            throw new UnauthorizedException("Invalid refresh token");

        if (existingToken.IsRevoked)
            throw new UnauthorizedException("Session invalidated. Please log in again");

        if (existingToken.ExpiresAt <= DateTime.UtcNow)
            throw new UnauthorizedException("Refresh token has expired. Please log in again");

        // Get associated user
        var user = await _userRepository.GetByIdAsync(existingToken.UserId, cancellationToken);
        if (user is null)
            throw new UnauthorizedException("Invalid refresh token");

        // Revoke old token
        existingToken.IsRevoked = true;
        existingToken.RevokedAt = DateTime.UtcNow;
        _refreshTokenRepository.Update(existingToken);

        // Generate new tokens
        string accessToken;
        string newRefreshTokenValue;

        try
        {
            accessToken = _jwtTokenService.GenerateAccessToken(user);
            newRefreshTokenValue = _jwtTokenService.GenerateRefreshToken();
        }
        catch (Exception ex)
        {
            throw new ApiException(500, "Authentication service unavailable. Please try again", innerException: ex);
        }

        var refreshTokenExpiry = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpirationDays);

        var newRefreshToken = new Domain.Entities.RefreshToken
        {
            Id = Guid.NewGuid(),
            TokenValue = newRefreshTokenValue,
            UserId = user.Id,
            ExpiresAt = refreshTokenExpiry,
            IsRevoked = false
        };

        await _refreshTokenRepository.AddAsync(newRefreshToken, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new RefreshTokenResponseDto
        {
            AccessToken = accessToken,
            RefreshToken = newRefreshTokenValue,
            AccessTokenExpiresAt = DateTime.UtcNow.AddMinutes(_jwtSettings.AccessTokenExpirationMinutes)
        };
    }
}
