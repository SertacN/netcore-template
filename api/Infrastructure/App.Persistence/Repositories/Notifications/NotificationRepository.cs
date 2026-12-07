using App.Application.Common.Notifications;
using App.Domain.Notifications;
using Microsoft.EntityFrameworkCore;

namespace App.Persistence.Repositories.Notifications;

internal sealed class NotificationRepository(AppDbContext db) : Repository<Notification>(db), INotificationRepository
{
    // A LEFT JOIN: a user who never saved settings has no row there, and still gets notified.
    // "Active" is User.IsActive written out, because SQL cannot call a C# method.
    public Task<NotificationRecipient?> GetRecipientAsync(Guid userId, DateTime now, CancellationToken ct) =>
        (from u in Db.Users
            where u.Id == userId
            join s in Db.UserSettings on u.Id equals s.UserId into settings
            from s in settings.DefaultIfEmpty()
            select new NotificationRecipient(
                u.Email,
                u.EmailVerifiedAt != null,
                u.DeletionRequestedAt == null
                && (u.SuspendedAt == null || (u.SuspendedUntil != null && u.SuspendedUntil <= now)),
                s != null && s.EmailNotifications))
        .FirstOrDefaultAsync(ct);

    public void AddDelivery(NotificationDelivery delivery) => Db.NotificationDeliveries.Add(delivery);

    public Task<NotificationDelivery?> GetDeliveryAsync(Guid deliveryId, CancellationToken ct) =>
        Db.NotificationDeliveries.FirstOrDefaultAsync(d => d.Id == deliveryId, ct);

    public Task ReassignAsync(Guid fromUserId, Guid toUserId, CancellationToken ct) =>
        Set.Where(n => n.UserId == fromUserId).ExecuteUpdateAsync(s => s.SetProperty(n => n.UserId, toUserId), ct);
}