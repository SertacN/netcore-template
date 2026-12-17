using App.Application.Common.Messaging;
using App.Application.Common.Trash;
using App.Application.Features.Auth.Lifecycle;

namespace App.API.BackgroundServices;

/// Once an hour: accounts here, the trash from Bölüm 12 on. Safe with several API instances:
/// deleting twice deletes nothing extra. ("30 days" means 30 days and up to an hour.)
internal sealed class PeriodicCleanup(IServiceScopeFactory scopes, ILogger<PeriodicCleanup> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1));
        do
        {
            try
            {
                // A BackgroundService is a singleton; repositories are scoped: a scope per run.
                await using var scope = scopes.CreateAsyncScope();
                var sender = scope.ServiceProvider.GetRequiredService<ISender>();

                var accounts = await sender.Send(new CleanUpAccountsCommand(), stoppingToken);
                if (accounts.Unverified + accounts.Deleted + accounts.StaleGuests > 0)
                    logger.LogInformation(
                        "Removed {Unverified} unverified, {Deleted} deleted and {StaleGuests} stale guest accounts",
                        accounts.Unverified, accounts.Deleted, accounts.StaleGuests);

                var emptied = await sender.Send(new EmptyTrashCommand(), stoppingToken);
                if (emptied > 0)
                    logger.LogInformation("Emptied {Count} rows from the trash", emptied);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Periodic cleanup failed"); // try again next hour
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}