using ProductApi.Application.DTOs;

namespace ProductApi.Application.Interfaces;

public interface IJwtTokenService
{
    (string token, DateTime expiresOn) GenerateAccessToken(string userName, IEnumerable<string> roles);
    string GenerateRefreshToken();
    (bool isValid, string? userName) ValidateExpiredAccessToken(string token);
}
