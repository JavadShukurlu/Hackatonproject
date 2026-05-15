using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using BackHackaton.Application.Common.Interfaces;
using BackHackaton.Application.Common.Models;
using BackHackaton.Domain.Enums;

namespace BackHackaton.API.Controllers;

/// <summary>Notifications — read, mark, list</summary>
[Authorize]
public class NotificationsController : BaseController
{
    private readonly INotificationService _notificationService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService _currentUser;

    public NotificationsController(INotificationService notificationService, IUnitOfWork unitOfWork, ICurrentUserService currentUser)
    {
        _notificationService = notificationService;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    /// <summary>Get current user's notifications</summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyNotifications(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] bool? unreadOnly = null,
        CancellationToken ct = default)
    {
        var userId = _currentUser.UserId!.Value;
        var paged = await _unitOfWork.Notifications.GetPagedAsync(
            page, pageSize,
            filter: n => n.UserId == userId && (unreadOnly == null || n.IsRead == !unreadOnly.Value),
            orderBy: q => q.OrderByDescending(n => n.CreatedAt),
            cancellationToken: ct);
        return Ok(ApiResponse<object>.Ok(paged));
    }

    /// <summary>Mark a single notification as read</summary>
    [HttpPatch("{id:guid}/read")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkAsRead(Guid id, CancellationToken ct)
    {
        await _notificationService.MarkAsReadAsync(id, ct);
        return Ok(ApiResponse.Ok("Notification marked as read."));
    }

    /// <summary>Mark all of current user's notifications as read</summary>
    [HttpPost("read-all")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> MarkAllAsRead(CancellationToken ct)
    {
        await _notificationService.MarkAllAsReadAsync(_currentUser.UserId!.Value, ct);
        return Ok(ApiResponse.Ok("All notifications marked as read."));
    }

    /// <summary>Broadcast notification to all users (Admin only)</summary>
    [HttpPost("broadcast")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Broadcast(
        [FromBody] BroadcastRequest request,
        CancellationToken ct)
    {
        await _notificationService.SendToAllAsync(request.Title, request.Message,
            request.Type ?? NotificationType.Info, ct);
        return Ok(ApiResponse.Ok("Broadcast sent."));
    }

    /// <summary>Get unread notification count</summary>
    [HttpGet("unread-count")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUnreadCount(CancellationToken ct)
    {
        var userId = _currentUser.UserId!.Value;
        var count = await _unitOfWork.Notifications.CountAsync(n => n.UserId == userId && !n.IsRead, ct);
        return Ok(ApiResponse<object>.Ok(new { count }));
    }
}

public record BroadcastRequest(string Title, string Message, NotificationType? Type = null);
