using MediatR;
using Microsoft.AspNetCore.Identity;
using BackHackaton.Application.Auth.DTOs;
using BackHackaton.Application.Common.Interfaces;
using BackHackaton.Application.Common.Models;
using BackHackaton.Domain.Entities;

namespace BackHackaton.Application.Auth.Commands;

public record RefreshTokenCommand(string AccessToken, string RefreshToken) : IRequest<Result<AuthResponse>>;

public class RefreshTokenCommandHandler : IRequestHandler<RefreshTokenCommand, Result<AuthResponse>>
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IJwtService _jwtService;
    private readonly IUnitOfWork _unitOfWork;

    public RefreshTokenCommandHandler(
        UserManager<ApplicationUser> userManager,
        IJwtService jwtService,
        IUnitOfWork unitOfWork)
    {
        _userManager = userManager;
        _jwtService = jwtService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<AuthResponse>> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        var principal = _jwtService.GetPrincipalFromExpiredToken(request.AccessToken);
        if (principal == null)
            return Result<AuthResponse>.Unauthorized("Invalid access token.");

        var jti = _jwtService.GetJtiFromToken(request.AccessToken);

        var storedToken = await _unitOfWork.RefreshTokens.FirstOrDefaultAsync(
            t => t.Token == request.RefreshToken, cancellationToken);

        if (storedToken == null || storedToken.JwtId != jti)
            return Result<AuthResponse>.Unauthorized("Invalid refresh token.");

        if (!storedToken.IsActive)
            return Result<AuthResponse>.Unauthorized("Refresh token has expired or been revoked.");

        var user = await _userManager.FindByIdAsync(storedToken.UserId.ToString());
        if (user == null || !user.IsActive)
            return Result<AuthResponse>.Unauthorized("User not found or inactive.");

        storedToken.IsUsed = true;

        var newAccessToken = _jwtService.GenerateAccessToken(user);
        var newRefreshTokenValue = _jwtService.GenerateRefreshToken();
        var newJti = _jwtService.GetJtiFromToken(newAccessToken) ?? Guid.NewGuid().ToString();

        var newRefreshToken = new RefreshToken
        {
            Token = newRefreshTokenValue,
            JwtId = newJti,
            UserId = user.Id,
            ExpiresAt = DateTime.UtcNow.AddDays(30),
            IpAddress = storedToken.IpAddress,
            DeviceInfo = storedToken.DeviceInfo
        };
        await _unitOfWork.RefreshTokens.AddAsync(newRefreshToken, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<AuthResponse>.Success(new AuthResponse(
            AccessToken: newAccessToken,
            RefreshToken: newRefreshTokenValue,
            AccessTokenExpires: DateTime.UtcNow.AddMinutes(60),
            RefreshTokenExpires: newRefreshToken.ExpiresAt,
            User: new UserAuthDto(user.Id, user.FirstName, user.LastName, user.Email!, user.Role.ToString(), user.IsEmailVerified, user.TwoFactorEnabled, user.AvatarUrl)
        ));
    }
}
