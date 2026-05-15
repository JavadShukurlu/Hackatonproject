using MediatR;
using Microsoft.AspNetCore.Identity;
using BackHackaton.Application.Common.Interfaces;
using BackHackaton.Application.Common.Models;
using BackHackaton.Domain.Entities;

namespace BackHackaton.Application.Auth.Commands;

public record VerifyEmailCommand(string Token) : IRequest<Result>;

public class VerifyEmailCommandHandler : IRequestHandler<VerifyEmailCommand, Result>
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IUnitOfWork _unitOfWork;

    public VerifyEmailCommandHandler(UserManager<ApplicationUser> userManager, IUnitOfWork unitOfWork)
    {
        _userManager = userManager;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(VerifyEmailCommand request, CancellationToken cancellationToken)
    {
        var verification = await _unitOfWork.EmailVerifications.FirstOrDefaultAsync(
            v => v.Token == request.Token, cancellationToken);

        if (verification == null || !verification.IsValid)
            return Result.Failure("Invalid or expired verification token.");

        var user = await _userManager.FindByIdAsync(verification.UserId.ToString());
        if (user == null)
            return Result.Failure("User not found.");

        user.IsEmailVerified = true;
        user.EmailConfirmed = true;
        verification.IsUsed = true;

        await _userManager.UpdateAsync(user);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
