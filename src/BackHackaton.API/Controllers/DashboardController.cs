using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using BackHackaton.Application.Common.Interfaces;
using BackHackaton.Application.Dashboard.Queries;

namespace BackHackaton.API.Controllers;

/// <summary>Dashboard stats, analytics and activity log</summary>
[Authorize(Policy = "AdminOnly")]
public class DashboardController : BaseController
{
    private readonly IMediator _mediator;
    private readonly IUnitOfWork _unitOfWork;

    public DashboardController(IMediator mediator, IUnitOfWork unitOfWork)
    {
        _mediator = mediator;
        _unitOfWork = unitOfWork;
    }

    /// <summary>Get overall dashboard statistics (cached 5 min)</summary>
    [HttpGet("stats")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetStats(CancellationToken ct)
    {
        var result = await _mediator.Send(new GetDashboardStatsQuery(), ct);
        return HandleResult(result);
    }

    /// <summary>Get analytics: registrations, messages, role distribution</summary>
    [HttpGet("analytics")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAnalytics([FromQuery] int daysBack = 30, CancellationToken ct = default)
    {
        var result = await _mediator.Send(new GetAnalyticsQuery(daysBack), ct);
        return HandleResult(result);
    }

    /// <summary>Get recent activity log</summary>
    [HttpGet("activity")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetActivity(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken ct = default)
    {
        var paged = await _unitOfWork.ActivityLogs.GetPagedAsync(
            page, pageSize,
            orderBy: q => q.OrderByDescending(a => a.CreatedAt),
            cancellationToken: ct);
        return Ok(paged);
    }
}
