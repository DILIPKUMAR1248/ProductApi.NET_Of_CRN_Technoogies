using ProductApi.Application.DTOs;
using ProductApi.Application.Interfaces;
using ProductApi.Domain.Entities;
using ProductApi.Domain.Exceptions;

namespace ProductApi.Application.Services;

/// <summary>
/// Demo credential check. Replace with a real user store (ASP.NET Identity, external IdP, etc.)
/// for production use.
/// </summary>
public class AuthService : IAuthService
{
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IUnitOfWork _unitOfWork;

    public AuthService(IJwtTokenService jwtTokenService, IUnitOfWork unitOfWork)
    {
        _jwtTokenService = jwtTokenService;
        _unitOfWork = unitOfWork;
    }

    public async Task<AuthResponseDto> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken = default)
    {
        // NOTE: Demo-only authentication. Swap this out for a real identity provider.
        if (request.UserName != "admin" || request.Password != "Password123!")
        {
            throw new BadRequestException("Invalid username or password.");
        }

        var (accessToken, expiresOn) = _jwtTokenService.GenerateAccessToken(request.UserName, new[] { "Admin" });
        var refreshToken = _jwtTokenService.GenerateRefreshToken();

        await _unitOfWork.RefreshTokens.AddAsync(new RefreshToken
        {
            Token = refreshToken,
            UserName = request.UserName,
            ExpiresOn = DateTime.UtcNow.AddDays(7),
            CreatedOn = DateTime.UtcNow
        }, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new AuthResponseDto { AccessToken = accessToken, RefreshToken = refreshToken, ExpiresOn = expiresOn };
    }

    public async Task<AuthResponseDto> RefreshAsync(RefreshRequestDto request, CancellationToken cancellationToken = default)
    {
        var (isValid, userName) = _jwtTokenService.ValidateExpiredAccessToken(request.AccessToken);
        if (!isValid || userName is null)
        {
            throw new BadRequestException("Invalid access token.");
        }

        var storedTokens = await _unitOfWork.RefreshTokens.FindAsync(
            rt => rt.Token == request.RefreshToken && rt.UserName == userName && !rt.Revoked,
            cancellationToken);

        var storedToken = storedTokens.FirstOrDefault();
        if (storedToken is null || storedToken.ExpiresOn < DateTime.UtcNow)
        {
            throw new BadRequestException("Invalid or expired refresh token.");
        }

        storedToken.Revoked = true;
        _unitOfWork.RefreshTokens.Update(storedToken);

        var (accessToken, expiresOn) = _jwtTokenService.GenerateAccessToken(userName, new[] { "Admin" });
        var newRefreshToken = _jwtTokenService.GenerateRefreshToken();

        await _unitOfWork.RefreshTokens.AddAsync(new RefreshToken
        {
            Token = newRefreshToken,
            UserName = userName,
            ExpiresOn = DateTime.UtcNow.AddDays(7),
            CreatedOn = DateTime.UtcNow
        }, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new AuthResponseDto { AccessToken = accessToken, RefreshToken = newRefreshToken, ExpiresOn = expiresOn };
    }
}
