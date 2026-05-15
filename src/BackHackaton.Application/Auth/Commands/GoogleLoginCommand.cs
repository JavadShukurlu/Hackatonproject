using MediatR;
using Microsoft.AspNetCore.Identity;
using BackHackaton.Application.Auth.DTOs;
using BackHackaton.Application.Common.Interfaces;
using BackHackaton.Application.Common.Models;
using BackHackaton.Domain.Entities;

namespace BackHackaton.Application.Auth.Commands;

public record GoogleLoginCommand(
    string IdToken,
    string? IpAddress = null,
    string? UserAgent = null) : IRequest<Result<AuthResponse>>;

public class GoogleLoginCommandHandler : IRequestHandler<GoogleLoginCommand, Result<AuthResponse>>
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IJwtService _jwtService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IGoogleAuthService _googleAuthService;

    public GoogleLoginCommandHandler(
        UserManager<ApplicationUser> userManager,
        IJwtService jwtService,
        IUnitOfWork unitOfWork,
        IGoogleAuthService googleAuthService)
    {
        _userManager = userManager;
        _jwtService = jwtService;
        _unitOfWork = unitOfWork;
        _googleAuthService = googleAuthService;
    }

    public async Task<Result<AuthResponse>> Handle(GoogleLoginCommand request, CancellationToken cancellationToken)
    {
        var googleUser = await _googleAuthService.VerifyIdTokenAsync(request.IdToken, cancellationToken);
        if (googleUser is null)
            return Result<AuthResponse>.Unauthorized("Invalid Google token.");

        var user = await _userManager.FindByLoginAsync("Google", googleUser.GoogleId);

        if (user is null)
        {
            user = await _userManager.FindByEmailAsync(googleUser.Email);

            if (user is null)
            {
                user = new ApplicationUser
                {
                    FirstName = googleUser.FirstName,
                    LastName = googleUser.LastName,
                    Email = googleUser.Email,
                    UserName = googleUser.Email,
                    AvatarUrl = googleUser.AvatarUrl,
                    IsEmailVerified = googleUser.EmailVerified,
                    EmailConfirmed = googleUser.EmailVerified,
                    SecurityStamp = Guid.NewGuid().ToString()
                };

                var createResult = await _userManager.CreateAsync(user);
                if (!createResult.Succeeded)
                    return Result<AuthResponse>.Failure(createResult.Errors.Select(e => e.Description).ToList());

                await _userManager.AddToRoleAsync(user, "User");
            }

            await _userManager.AddLoginAsync(user, new UserLoginInfo("Google", googleUser.GoogleId, "Google"));
        }

        if (!user.IsActive)
            return Result<AuthResponse>.Forbidden("Account is deactivated.");

        var accessToken = _jwtService.GenerateAccessToken(user);
        var refreshTokenValue = _jwtService.GenerateRefreshToken();
        var jti = _jwtService.GetJtiFromToken(accessToken) ?? Guid.NewGuid().ToString();

        var existingTokens = await _unitOfWork.RefreshTokens.FindAsync(
            t => t.UserId == user.Id && !t.IsRevoked, cancellationToken);
        foreach (var old in existingTokens)
            old.IsRevoked = true;

        var refreshToken = new RefreshToken
        {
            Token = refreshTokenValue,
            JwtId = jti,
            UserId = user.Id,
            ExpiresAt = DateTime.UtcNow.AddDays(30),
            IpAddress = request.IpAddress,
            DeviceInfo = request.UserAgent
        };
        await _unitOfWork.RefreshTokens.AddAsync(refreshToken, cancellationToken);

        var session = new UserSession
        {
            UserId = user.Id,
            SessionToken = refreshTokenValue,
            IpAddress = request.IpAddress,
            UserAgent = request.UserAgent,
            ExpiresAt = DateTime.UtcNow.AddDays(30)
        };
        await _unitOfWork.Sessions.AddAsync(session, cancellationToken);

        user.LastLoginAt = DateTime.UtcNow;
        await _userManager.UpdateAsync(user);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var response = new AuthResponse(
            AccessToken: accessToken,
            RefreshToken: refreshTokenValue,
            AccessTokenExpires: DateTime.UtcNow.AddMinutes(60),
            RefreshTokenExpires: refreshToken.ExpiresAt,
            User: new UserAuthDto(user.Id, user.FirstName, user.LastName, user.Email!, user.Role.ToString(), user.IsEmailVerified, user.TwoFactorEnabled, user.AvatarUrl)
        );

        return Result<AuthResponse>.Success(response);
    }
}
