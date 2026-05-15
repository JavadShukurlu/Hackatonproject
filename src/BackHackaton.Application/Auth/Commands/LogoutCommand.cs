using MediatR;
using BackHackaton.Application.Common.Interfaces;
using BackHackaton.Application.Common.Models;
using BackHackaton.Domain.Entities;
using BackHackaton.Domain.Enums;

namespace BackHackaton.Application.Auth.Commands;

public record LogoutCommand(Guid UserId, string RefreshToken) : IRequest<Result>;

public class LogoutCommandHandler : IRequestHandler<LogoutCommand, Result>
{
    private readonly IUnitOfWork _unitOfWork;

    public LogoutCommandHandler(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

    public async Task<Result> Handle(LogoutCommand request, CancellationToken cancellationToken)
    {
        var token = await _unitOfWork.RefreshTokens.FirstOrDefaultAsync(
            t => t.Token == request.RefreshToken && t.UserId == request.UserId, cancellationToken);

        if (token != null)
        {
            token.IsRevoked = true;
        }

        var session = await _unitOfWork.Sessions.FirstOrDefaultAsync(
            s => s.SessionToken == request.RefreshToken && s.UserId == request.UserId, cancellationToken);

        if (session != null)
        {
            session.IsActive = false;
        }

        await _unitOfWork.ActivityLogs.AddAsync(new ActivityLog
        {
            UserId = request.UserId,
            ActivityType = ActivityType.Logout,
            Description = "User logged out"
        }, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
