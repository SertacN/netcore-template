using App.Application.Common.Abstractions;
using App.Application.Common.Messaging;
using App.Application.Common.Observability;
using App.Application.Features.Reminders.Jobs;

namespace App.Application.Features.Reminders.Commands;

/// Claims the due reminders and hands each to Hangfire. Returns how many it claimed.
public sealed record DispatchDueRemindersCommand(int BatchSize) : IRequest<int>;

internal sealed class DispatchDueRemindersHandler(IReminderRepository reminders, IJobQueue jobs, TimeProvider time)
    : IRequestHandler<DispatchDueRemindersCommand, int>
{
    public async Task<int> Handle(DispatchDueRemindersCommand request, CancellationToken ct)
    {
        // Already committed: ClaimDueAsync runs immediately, these rows are now Triggered.
        var due = await reminders.ClaimDueAsync(time.GetUtcNow().UtcDateTime, request.BatchSize, ct);

        // One job per reminder: a failing delivery is retried alone, not with the whole batch.
        foreach (var reminder in due)
            jobs.Enqueue<ReminderDueJob, ReminderDuePayload>(new(reminder.UserId, reminder.Id));

        AppMetrics.RemindersDispatched.Add(due.Count);
        return due.Count;
    }
}