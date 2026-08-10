namespace PharmacyProjectGRA.Application.DTOs.Notifications;

public class NotificationSummaryDto
{
    public int TotalCount { get; set; }
    public int UnreadCount { get; set; }
    public int ReadCount { get; set; }
    public DateTime? LatestCreatedAtUtc { get; set; }
    public IReadOnlyList<NotificationTypeCountDto> UnreadByType { get; set; } = [];
}

public class UnreadNotificationCountDto
{
    public int UnreadCount { get; set; }
}
