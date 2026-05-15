using MediatR;
using Microsoft.AspNetCore.Identity;
using BackHackaton.Application.Auth.DTOs;
using BackHackaton.Application.Common.Interfaces;
using BackHackaton.Application.Common.Models;
using BackHackaton.Domain.Entities;
using BackHackaton.Domain.Enums;

namespace BackHackaton.Application.Auth.Commands;

// ── Enable 2FA (generates secret + QR) ──────────────────────────────────────
public record Enable2FACommand(Guid UserId, string Password) : IRequest<Result<TwoFactorSetupResponse>>;

public class Enable2FACommandHandler : IRequestHandler<Enable2FACommand, Result<TwoFactorSetupResponse>>
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ITwoFactorService _twoFactorService;

    public Enable2FACommandHandler(UserManager<ApplicationUser> userManager, ITwoFactorService twoFactorService)
    {
        _userManager = userManager;
        _twoFactorService = twoFactorService;
    }

    public async Task<Result<TwoFactorSetupResponse>> Handle(Enable2FACommand request, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(request.UserId.ToString());
        if (user == null) return Result<TwoFactorSetupResponse>.NotFound();

        if (!await _userManager.CheckPasswordAsync(user, request.Password))
            return Result<TwoFactorSetupResponse>.Unauthorized("Invalid password.");

        var secretKey = _twoFactorService.GenerateSecretKey();
        var qrUri = _twoFactorService.GetQrCodeUri(user.Email!, secretKey, "BackHackaton");

        user.TwoFactorSecretKey = secretKey;
        await _userManager.UpdateAsync(user);

        return Result<TwoFactorSetupResponse>.Success(new TwoFactorSetupResponse(secretKey, qrUri));
    }
}

// ── Confirm 2FA Setup ────────────────────────────────────────────────────────
public record Verify2FASetupCommand(Guid UserId, string Code, string SecretKey) : IRequest<Result>;

public class Verify2FASetupCommandHandler : IRequestHandler<Verify2FASetupCommand, Result>
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ITwoFactorService _twoFactorService;
    private readonly IUnitOfWork _unitOfWork;

    public Verify2FASetupCommandHandler(UserManager<ApplicationUser> userManager, ITwoFactorService twoFactorService, IUnitOfWork unitOfWork)
    {
        _userManager = userManager;
        _twoFactorService = twoFactorService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(Verify2FASetupCommand request, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(request.UserId.ToString());
        if (user == null) return Result.Failure("User not found.");

        if (!_twoFactorService.ValidateTotp(request.SecretKey, request.Code))
            return Result.Failure("Invalid TOTP code.");

        user.TwoFactorEnabled = true;
        user.IsTwoFactorSetup = true;
        user.TwoFactorSecretKey = request.SecretKey;
        await _userManager.UpdateAsync(user);

        await _unitOfWork.ActivityLogs.AddAsync(new ActivityLog
        {
            UserId = user.Id,
            ActivityType = ActivityType.TwoFactorEnabled,
            Description = "Two-factor authentication enabled"
        }, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}

// ── Disable 2FA ──────────────────────────────────────────────────────────────
public record Disable2FACommand(Guid UserId, string Password, string Code) : IRequest<Result>;

public class Disable2FACommandHandler : IRequestHandler<Disable2FACommand, Result>
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ITwoFactorService _twoFactorService;
    private readonly IUnitOfWork _unitOfWork;

    public Disable2FACommandHandler(UserManager<ApplicationUser> userManager, ITwoFactorService twoFactorService, IUnitOfWork unitOfWork)
    {
        _userManager = userManager;
        _twoFactorService = twoFactorService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(Disable2FACommand request, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(request.UserId.ToString());
        if (user == null) return Result.Failure("User not found.");

        if (!await _userManager.CheckPasswordAsync(user, request.Password))
            return Result.Failure("Invalid password.");

        if (!_twoFactorService.ValidateTotp(user.TwoFactorSecretKey!, request.Code))
            return Result.Failure("Invalid TOTP code.");

        user.TwoFactorEnabled = false;
        user.IsTwoFactorSetup = false;
        user.TwoFactorSecretKey = null;
        await _userManager.UpdateAsync(user);

        await _unitOfWork.ActivityLogs.AddAsync(new ActivityLog
        {
            UserId = user.Id,
            ActivityType = ActivityType.TwoFactorDisabled,
            Description = "Two-factor authentication disabled"
        }, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
