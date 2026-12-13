using App.Application.Common.Guests;

namespace App.Application.Common.Notifications;

internal sealed class NotificationsGuestMerger(IPushDeviceRepository devices, INotificationRepository notifications)
    : IGuestMerger
{
    public async Task MergeAsync(Guid guestId, Guid userId, CancellationToken ct)
    {
        await devices.ReassignAsync(guestId, userId, ct);
        await notifications.ReassignAsync(guestId, userId, ct);
    }
}