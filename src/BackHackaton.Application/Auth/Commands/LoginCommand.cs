using MediatR;
using Microsoft.AspNetCore.Identity;
using BackHackaton.Application.Auth.DTOs;
using BackHackaton.Application.Common.Interfaces;
using BackHackaton.Application.Common.Models;
using BackHackaton.Domain.Entities;
using BackHackaton.Domain.Enums;

namespace BackHackaton.Application.Auth.Commands;

public record LoginCommand(
    string Email,
    string Password,
    string? TwoFactorCode = null,
    string? IpAddress = null,
    string? UserAgent = null
) : IRequest<Result<AuthResponse>>;

public class LoginCommandHandler : IRequestHandler<LoginCommand, Result<AuthResponse>>
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IJwtService _jwtService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITwoFactorService _twoFactorService;

    public LoginCommandHandler(
        UserManager<ApplicationUser> userManager,
        IJwtService jwtService,
        IUnitOfWork unitOfWork,
        ITwoFactorService twoFactorService)
    {
        _userManager = userManager;
        _jwtService = jwtService;
        _unitOfWork = unitOfWork;
        _twoFactorService = twoFactorService;
    }

    public async Task<Result<AuthResponse>> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user == null || !await _userManager.CheckPasswordAsync(user, request.Password))
        {
            await LogActivity(null, ActivityType.Login, "Failed login attempt", request.IpAddress, request.UserAgent, false, cancellationToken);
            return Result<AuthResponse>.Unauthorized("Invalid credentials.");
        }

        if (!user.IsActive)
            return Result<AuthResponse>.Forbidden("Account is deactivated.");

        if (user.TwoFactorEnabled && user.IsTwoFactorSetup)
        {
            if (string.IsNullOrEmpty(request.TwoFactorCode))
                return Result<AuthResponse>.Failure("Two-factor code is required.", 428);

            if (!_twoFactorService.ValidateTotp(user.TwoFactorSecretKey!, request.TwoFactorCode))
            {
                await LogActivity(user.Id, ActivityType.Login, "Failed 2FA verification", request.IpAddress, request.UserAgent, false, cancellationToken);
                return Result<AuthResponse>.Unauthorized("Invalid two-factor code.");
            }
        }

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

        await LogActivity(user.Id, ActivityType.Login, "Successful login", request.IpAddress, request.UserAgent, true, cancellationToken);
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

    private async Task LogActivity(Guid? userId, ActivityType type, string description, string? ip, string? ua, bool success, CancellationToken ct)
    {
        await _unitOfWork.ActivityLogs.AddAsync(new ActivityLog
        {
            UserId = userId,
            ActivityType = type,
            Description = description,
            IpAddress = ip,
            UserAgent = ua,
            IsSuccess = success
        }, ct);
    }
}
