using MediatR;
using Microsoft.AspNetCore.Identity;
using BackHackaton.Application.Auth.DTOs;
using BackHackaton.Application.Common.Interfaces;
using BackHackaton.Application.Common.Models;
using BackHackaton.Domain.Entities;

namespace BackHackaton.Application.Auth.Commands;

public record RegisterCommand(
    string FirstName,
    string LastName,
    string Email,
    string Password
) : IRequest<Result<AuthResponse>>;

public class RegisterCommandHandler : IRequestHandler<RegisterCommand, Result<AuthResponse>>
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IJwtService _jwtService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEmailService _emailService;

    public RegisterCommandHandler(
        UserManager<ApplicationUser> userManager,
        IJwtService jwtService,
        IUnitOfWork unitOfWork,
        IEmailService emailService)
    {
        _userManager = userManager;
        _jwtService = jwtService;
        _unitOfWork = unitOfWork;
        _emailService = emailService;
    }

    public async Task<Result<AuthResponse>> Handle(RegisterCommand request, CancellationToken cancellationToken)
    {
        var existingUser = await _userManager.FindByEmailAsync(request.Email);
        if (existingUser != null)
            return Result<AuthResponse>.Failure("Email already registered.");

        var user = new ApplicationUser
        {
            FirstName = request.FirstName,
            LastName = request.LastName,
            Email = request.Email,
            UserName = request.Email,
            SecurityStamp = Guid.NewGuid().ToString()
        };

        var identityResult = await _userManager.CreateAsync(user, request.Password);
        if (!identityResult.Succeeded)
            return Result<AuthResponse>.Failure(identityResult.Errors.Select(e => e.Description).ToList());

        await _userManager.AddToRoleAsync(user, "User");

        var verificationToken = Guid.NewGuid().ToString("N");
        var emailVerification = new EmailVerification
        {
            UserId = user.Id,
            Token = verificationToken,
            ExpiresAt = DateTime.UtcNow.AddHours(24)
        };
        await _unitOfWork.EmailVerifications.AddAsync(emailVerification, cancellationToken);

        var accessToken = _jwtService.GenerateAccessToken(user);
        var refreshTokenValue = _jwtService.GenerateRefreshToken();
        var jti = _jwtService.GetJtiFromToken(accessToken) ?? Guid.NewGuid().ToString();

        var refreshToken = new RefreshToken
        {
            Token = refreshTokenValue,
            JwtId = jti,
            UserId = user.Id,
            ExpiresAt = DateTime.UtcNow.AddDays(30)
        };
        await _unitOfWork.RefreshTokens.AddAsync(refreshToken, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _emailService.SendEmailVerificationAsync(user.Email!, user.FullName, verificationToken, cancellationToken);
        await _emailService.SendWelcomeEmailAsync(user.Email!, user.FullName, cancellationToken);

        var response = new AuthResponse(
            AccessToken: accessToken,
            RefreshToken: refreshTokenValue,
            AccessTokenExpires: DateTime.UtcNow.AddMinutes(60),
            RefreshTokenExpires: refreshToken.ExpiresAt,
            User: new UserAuthDto(user.Id, user.FirstName, user.LastName, user.Email!, user.Role.ToString(), user.IsEmailVerified, user.TwoFactorEnabled, user.AvatarUrl)
        );

        return Result<AuthResponse>.Success(response, 201);
    }
}
