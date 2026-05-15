using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using BackHackaton.Application.Common.Interfaces;
using BackHackaton.Domain.Entities;
using BackHackaton.Domain.Enums;
using BackHackaton.Infrastructure.Hubs;

namespace BackHackaton.Infrastructure.Services;

public class NotificationService : INotificationService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IHubContext<NotificationHub> _hubContext;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(IUnitOfWork unitOfWork, IHubContext<NotificationHub> hubContext, ILogger<NotificationService> logger)
    {
        _unitOfWork = unitOfWork;
        _hubContext = hubContext;
        _logger = logger;
    }

    public async Task SendToUserAsync(Guid userId, string title, string message, NotificationType type = NotificationType.Info, string? actionUrl = null, CancellationToken cancellationToken = default)
    {
        var notification = new Notification
        {
            UserId = userId,
            Title = title,
            Message = message,
            Type = type,
            ActionUrl = actionUrl
        };

        await _unitOfWork.Notifications.AddAsync(notification, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _hubContext.Clients.Group(userId.ToString()).SendAsync("ReceiveNotification", new
        {
            notification.Id,
            notification.Title,
            notification.Message,
            Type = type.ToString(),
            notification.ActionUrl,
            notification.CreatedAt
        }, cancellationToken);

        _logger.LogInformation("Notification sent to user {UserId}: {Title}", userId, title);
    }

    public async Task SendToAllAsync(string title, string message, NotificationType type = NotificationType.Info, CancellationToken cancellationToken = default)
    {
        await _hubContext.Clients.All.SendAsync("ReceiveNotification", new
        {
            Title = title,
            Message = message,
            Type = type.ToString(),
            CreatedAt = DateTime.UtcNow
        }, cancellationToken);
    }

    public async Task SendToRoleAsync(string role, string title, string message, NotificationType type = NotificationType.Info, CancellationToken cancellationToken = default)
    {
        await _hubContext.Clients.Group($"role:{role}").SendAsync("ReceiveNotification", new
        {
            Title = title,
            Message = message,
            Type = type.ToString(),
            CreatedAt = DateTime.UtcNow
        }, cancellationToken);
    }

    public async Task MarkAsReadAsync(Guid notificationId, CancellationToken cancellationToken = default)
    {
        var notification = await _unitOfWork.Notifications.GetByIdAsync(notificationId, cancellationToken);
        if (notification == null) return;

        notification.IsRead = true;
        notification.ReadAt = DateTime.UtcNow;
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task MarkAllAsReadAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var notifications = await _unitOfWork.Notifications.FindAsync(
            n => n.UserId == userId && !n.IsRead, cancellationToken);

        foreach (var n in notifications)
        {
            n.IsRead = true;
            n.ReadAt = DateTime.UtcNow;
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
