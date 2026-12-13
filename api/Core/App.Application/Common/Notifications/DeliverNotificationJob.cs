using App.Application.Common.Abstractions;
using App.Domain.Notifications;

namespace App.Application.Common.Notifications;

public sealed record DeliverNotificationPayload(Guid DeliveryId);

/// Carries one notification over one channel. Throws on failure, so Hangfire retries it;
/// the row keeps the attempt count and the last error either way.
public sealed class DeliverNotificationJob(
    INotificationRepository notifications,
    IPushDeviceRepository devices,
    IRealtimeNotifier realtime,
    IPushGateway push,
    IEmailSender email,
    IUnitOfWork unitOfWork,
    TimeProvider time)
    : IBackgroundJob<DeliverNotificationPayload>
{
    public async Task ExecuteAsync(DeliverNotificationPayload payload, CancellationToken ct)
    {
        var delivery = await notifications.GetDeliveryAsync(payload.DeliveryId, ct);
        if (delivery is null || delivery.Status == DeliveryStatus.Sent)
            return; // done already: a retry must not send it twice
        var notification = await notifications.GetByIdAsync(delivery.NotificationId, ct);
        if (notification is null)
            return;

        delivery.Attempts++;
        try
        {
            await (delivery.Channel switch
            {
                NotificationChannel.Realtime => realtime.SendToUserAsync(notification.UserId, notification.Type,
                    new
                    {
                        notification.Id, notification.Type, notification.Title, notification.Body, notification.SourceId
                    }, ct),
                NotificationChannel.Push => PushAsync(notification, ct),
                NotificationChannel.Email => EmailAsync(notification, ct),
                _ => throw new InvalidOperationException($"Unknown channel {delivery.Channel}"),
            });

            delivery.Status = DeliveryStatus.Sent;
            delivery.SentAt = time.GetUtcNow().UtcDateTime;
            delivery.LastError = null;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            delivery.Status = DeliveryStatus.Failed;
            delivery.LastError = ex.Message.Length > 500 ? ex.Message[..500] : ex.Message;
            await unitOfWork.SaveChangesAsync(ct);
            throw; // Hangfire tries again; after the last attempt the row stays Failed
        }

        await unitOfWork.SaveChangesAsync(ct);
    }

    private async Task PushAsync(Notification notification, CancellationToken ct)
    {
        // The app routes on these: open the reminder whose id is sourceId, say.
        var message = new PushMessage(notification.Title, notification.Body, new Dictionary<string, string>
        {
            ["type"] = notification.Type,
            ["notificationId"] = notification.Id.ToString(),
            ["sourceId"] = notification.SourceId?.ToString() ?? "",
        });

        // Every device of the user. A dead token is forgotten; an outage throws (retry).
        foreach (var device in await devices.ListForUserAsync(notification.UserId, ct))
        {
            if (await push.SendAsync(device.Provider, device.Token, message, ct) == PushResult.InvalidToken)
                devices.Remove(device);
        }
    }

    private async Task EmailAsync(Notification notification, CancellationToken ct)
    {
        // Read again, not trusted from the queue: the user may have turned e-mails off since.
        var recipient = await notifications.GetRecipientAsync(notification.UserId, time.GetUtcNow().UtcDateTime, ct);
        if (recipient is not { EmailNotifications: true, EmailVerified: true, Email: { } address })
            return;

        await email.SendAsync(new EmailMessage(address, notification.Title, notification.Body ?? notification.Title),
            ct);
    }
}