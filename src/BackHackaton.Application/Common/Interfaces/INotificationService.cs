using BackHackaton.Domain.Enums;

namespace BackHackaton.Application.Common.Interfaces;

public interface INotificationService
{
    Task SendToUserAsync(Guid userId, string title, string message, NotificationType type = NotificationType.Info, string? actionUrl = null, CancellationToken cancellationToken = default);
    Task SendToAllAsync(string title, string message, NotificationType type = NotificationType.Info, CancellationToken cancellationToken = default);
    Task SendToRoleAsync(string role, string title, string message, NotificationType type = NotificationType.Info, CancellationToken cancellationToken = default);
    Task MarkAsReadAsync(Guid notificationId, CancellationToken cancellationToken = default);
    Task MarkAllAsReadAsync(Guid userId, CancellationToken cancellationToken = default);
}
