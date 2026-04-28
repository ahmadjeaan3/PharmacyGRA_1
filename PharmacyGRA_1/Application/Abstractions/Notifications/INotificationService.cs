using PharmacyProjectGRA.Application.DTOs.Notifications;

namespace PharmacyProjectGRA.Application.Abstractions.Notifications;

public interface INotificationService
{
    Task CreateAsync(
        Guid userId,
        string type,
        string title,
        string message,
        Guid? relatedEntityId = null,
        string? relatedEntityType = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<NotificationDto>> GetMyNotificationsAsync(
        Guid userId,
        int take = 20,
        bool unreadOnly = false,
        string? type = null,
        CancellationToken cancellationToken = default);

    Task<NotificationSummaryDto> GetMySummaryAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<int> GetUnreadCountAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<NotificationDto> MarkAsReadAsync(Guid userId, Guid notificationId, CancellationToken cancellationToken = default);
    Task<int> MarkAllAsReadAsync(Guid userId, CancellationToken cancellationToken = default);
}
