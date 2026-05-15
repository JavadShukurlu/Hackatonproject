using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using BackHackaton.Application.Common.Interfaces;
using BackHackaton.Application.Common.Models;
using BackHackaton.Application.Dashboard.DTOs;
using BackHackaton.Domain.Entities;

namespace BackHackaton.Application.Dashboard.Queries;

public record GetDashboardStatsQuery : IRequest<Result<DashboardStatsDto>>;

public class GetDashboardStatsQueryHandler : IRequestHandler<GetDashboardStatsQuery, Result<DashboardStatsDto>>
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICacheService _cache;

    public GetDashboardStatsQueryHandler(UserManager<ApplicationUser> userManager, IUnitOfWork unitOfWork, ICacheService cache)
    {
        _userManager = userManager;
        _unitOfWork = unitOfWork;
        _cache = cache;
    }

    public async Task<Result<DashboardStatsDto>> Handle(GetDashboardStatsQuery request, CancellationToken cancellationToken)
    {
        const string cacheKey = "dashboard:stats";

        var cached = await _cache.GetAsync<DashboardStatsDto>(cacheKey, cancellationToken);
        if (cached != null) return Result<DashboardStatsDto>.Success(cached);

        var today = DateTime.UtcNow.Date;
        var totalUsers = await _userManager.Users.CountAsync(cancellationToken);
        var activeUsers = await _userManager.Users.CountAsync(u => u.IsActive, cancellationToken);
        var newUsersToday = await _userManager.Users.CountAsync(u => u.CreatedAt >= today, cancellationToken);

        var totalMessages = await _unitOfWork.ChatMessages.CountAsync(cancellationToken: cancellationToken);
        var messagesToday = await _unitOfWork.ChatMessages.CountAsync(m => m.CreatedAt >= today, cancellationToken);

        var totalFiles = await _unitOfWork.FileUploads.CountAsync(cancellationToken: cancellationToken);
        var fileSizeQuery = _unitOfWork.FileUploads.Query();
        var totalFileSizeBytes = await fileSizeQuery.SumAsync(f => f.SizeInBytes, cancellationToken);

        var activeSessions = await _unitOfWork.Sessions.CountAsync(
            s => s.IsActive && s.ExpiresAt > DateTime.UtcNow, cancellationToken);

        var totalNotifications = await _unitOfWork.Notifications.CountAsync(cancellationToken: cancellationToken);
        var unreadNotifications = await _unitOfWork.Notifications.CountAsync(n => !n.IsRead, cancellationToken);

        var stats = new DashboardStatsDto(
            totalUsers, activeUsers, newUsersToday,
            totalMessages, messagesToday,
            totalFiles, totalFileSizeBytes,
            activeSessions,
            totalNotifications, unreadNotifications
        );

        await _cache.SetAsync(cacheKey, stats, TimeSpan.FromMinutes(5), cancellationToken);
        return Result<DashboardStatsDto>.Success(stats);
    }
}
