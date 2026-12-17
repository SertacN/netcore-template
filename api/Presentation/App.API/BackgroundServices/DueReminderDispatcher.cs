using App.Application.Common.Messaging;
using App.Application.Features.Reminders.Commands;

namespace App.API.BackgroundServices;

/// Every PollInterval, claims the due reminders and queues their delivery.
internal sealed class DueReminderDispatcher(IServiceScopeFactory scopes, ILogger<DueReminderDispatcher> logger)
    : BackgroundService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(30);
    private const int BatchSize = 100;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // PeriodicTimer never overlaps: the next tick waits until this one has finished.
        using var timer = new PeriodicTimer(PollInterval);
        do
        {
            try
            {
                int claimed;
                do
                {
                    // A BackgroundService is a singleton; DbContext and repositories are scoped.
                    // So: a fresh scope per batch, exactly like an HTTP request gets one.
                    await using var scope = scopes.CreateAsyncScope();
                    var sender = scope.ServiceProvider.GetRequiredService<ISender>();
                    claimed = await sender.Send(new DispatchDueRemindersCommand(BatchSize), stoppingToken);
                } while (claimed == BatchSize); // a full batch: more may be waiting (e.g. after downtime)
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // One bad tick (database restarting, say) must not kill the loop.
                logger.LogError(ex, "Dispatching due reminders failed");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}