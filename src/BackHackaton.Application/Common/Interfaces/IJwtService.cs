using System.Security.Claims;
using BackHackaton.Domain.Entities;

namespace BackHackaton.Application.Common.Interfaces;

public interface IJwtService
{
    string GenerateAccessToken(ApplicationUser user);
    string GenerateRefreshToken();
    ClaimsPrincipal? GetPrincipalFromExpiredToken(string token);
    string? GetJtiFromToken(string token);
    bool ValidateToken(string token);
}
