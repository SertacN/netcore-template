using App.Application.Common.Abstractions;
using App.Domain.Notifications;

namespace App.Application.Common.Notifications;

internal sealed class Notifier(
    INotificationRepository notifications,
    IPushDeviceRepository devices,
    IUnitOfWork unitOfWork,
    IJobQueue jobs,
    TimeProvider time)
    : INotifier
{
    public async Task NotifyAsync(NotificationRequest request, CancellationToken ct)
    {
        var recipient = await notifications.GetRecipientAsync(request.UserId, time.GetUtcNow().UtcDateTime, ct);
        if (recipient is not { Active: true })
            return; // no such user, or suspended, or waiting to be deleted

        var notification = new Notification
        {
            UserId = request.UserId,
            Type = request.Type,
            Title = request.Title,
            Body = request.Body,
            SourceId = request.SourceId,
        };
        notifications.Add(notification);

        // Open tabs always; phones if there are any; e-mail only when the user asked for it.
        List<NotificationChannel> channels = [NotificationChannel.Realtime];
        if (await devices.AnyForUserAsync(request.UserId, ct))
            channels.Add(NotificationChannel.Push);
        if (recipient is { EmailNotifications: true, EmailVerified: true })
            channels.Add(NotificationChannel.Email);

        var deliveries = channels
            .Select(channel => new NotificationDelivery { NotificationId = notification.Id, Channel = channel })
            .ToList();
        deliveries.ForEach(notifications.AddDelivery);
        await unitOfWork.SaveChangesAsync(ct);

        // After the save: a job must never look for a row that is not there yet.
        foreach (var delivery in deliveries)
            jobs.Enqueue<DeliverNotificationJob, DeliverNotificationPayload>(new(delivery.Id));
    }
}