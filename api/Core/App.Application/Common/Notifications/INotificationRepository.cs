using App.Application.Common.Abstractions;
using App.Domain.Notifications;

namespace App.Application.Common.Notifications;

/// Where a notification may go, read in one query from Users and UserSettings.
public sealed record NotificationRecipient(string? Email, bool EmailVerified, bool Active, bool EmailNotifications);

public interface INotificationRepository : IRepository<Notification>
{
    Task<NotificationRecipient?> GetRecipientAsync(Guid userId, DateTime now, CancellationToken ct);
    void AddDelivery(NotificationDelivery delivery);
    Task<NotificationDelivery?> GetDeliveryAsync(Guid deliveryId, CancellationToken ct);

    /// Runs immediately: one user's notification history becomes another's.
    Task ReassignAsync(Guid fromUserId, Guid toUserId, CancellationToken ct);
}