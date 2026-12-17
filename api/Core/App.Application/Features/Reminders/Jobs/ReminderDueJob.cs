using App.Application.Common.Abstractions;
using App.Application.Common.Notifications;
using App.Domain.Reminders;

namespace App.Application.Features.Reminders.Jobs;

/// A job carries ids, never rows: the row may have changed since it was queued.
public sealed record ReminderDuePayload(Guid UserId, Guid ReminderId);

/// Hands a due reminder to the notification system, which picks the channels and retries each.
public sealed class ReminderDueJob(IReminderRepository reminders, INotifier notifier)
    : IBackgroundJob<ReminderDuePayload>
{
    public async Task ExecuteAsync(ReminderDuePayload payload, CancellationToken ct)
    {
        // Ownership is part of the query in a worker too.
        var reminder = await reminders.GetOwnedAsync(payload.UserId, payload.ReminderId, ct);

        // Deleted, finished or rescheduled since it was claimed: nothing to send.
        if (reminder is null || reminder.Status != ReminderStatus.Triggered)
            return;

        // SourceId = the reminder: the app opens it when the push is tapped.
        await notifier.NotifyAsync(
            new NotificationRequest(payload.UserId, "reminder.due", reminder.Title, reminder.Note, reminder.Id), ct);
    }
}