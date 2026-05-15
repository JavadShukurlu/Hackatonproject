using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using BackHackaton.Application.Common.Interfaces;
using BackHackaton.Application.Common.Models;
using BackHackaton.Application.Dashboard.DTOs;
using BackHackaton.Domain.Entities;

namespace BackHackaton.Application.Dashboard.Queries;

public record GetAnalyticsQuery(int DaysBack = 30) : IRequest<Result<AnalyticsDto>>;

public class GetAnalyticsQueryHandler : IRequestHandler<GetAnalyticsQuery, Result<AnalyticsDto>>
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IUnitOfWork _unitOfWork;

    public GetAnalyticsQueryHandler(UserManager<ApplicationUser> userManager, IUnitOfWork unitOfWork)
    {
        _userManager = userManager;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<AnalyticsDto>> Handle(GetAnalyticsQuery request, CancellationToken cancellationToken)
    {
        var from = DateTime.UtcNow.Date.AddDays(-request.DaysBack);

        var userRegistrations = await _userManager.Users
            .Where(u => u.CreatedAt >= from)
            .GroupBy(u => u.CreatedAt.Date)
            .Select(g => new DailyStatDto(g.Key, g.Count()))
            .OrderBy(d => d.Date)
            .ToListAsync(cancellationToken);

        var messageActivity = await _unitOfWork.ChatMessages.Query()
            .Where(m => m.CreatedAt >= from)
            .GroupBy(m => m.CreatedAt.Date)
            .Select(g => new DailyStatDto(g.Key, g.Count()))
            .OrderBy(d => d.Date)
            .ToListAsync(cancellationToken);

        var totalUsers = await _userManager.Users.CountAsync(cancellationToken);
        var roleGroups = await _userManager.Users
            .GroupBy(u => u.Role)
            .Select(g => new { Role = g.Key.ToString(), Count = g.Count() })
            .ToListAsync(cancellationToken);

        var roleDistribution = roleGroups.Select(r =>
            new RoleDistributionDto(r.Role, r.Count, totalUsers > 0 ? Math.Round((double)r.Count / totalUsers * 100, 2) : 0));

        var recentActivities = await _unitOfWork.ActivityLogs.Query()
            .Include(a => a.User)
            .OrderByDescending(a => a.CreatedAt)
            .Take(50)
            .Select(a => new ActivityStatDto(
                a.Id, a.ActivityType.ToString(), a.Description,
                a.User != null ? a.User.FullName : null,
                a.IpAddress, a.IsSuccess, a.CreatedAt))
            .ToListAsync(cancellationToken);

        return Result<AnalyticsDto>.Success(new AnalyticsDto(
            userRegistrations, messageActivity, roleDistribution, recentActivities));
    }
}
