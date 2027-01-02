using System.Collections.Concurrent;
using App.Application.Common.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace App.IntegrationTests.Support;

/// Stands in for Hangfire: jobs wait here until the test runs them, so nothing depends on timing.
public sealed class QueuedJobs : IJobQueue
{
    private readonly ConcurrentQueue<Func<IServiceProvider, Task>> _jobs = new();

    public void Enqueue<TJob, TPayload>(TPayload payload) where TJob : IBackgroundJob<TPayload> =>
        _jobs.Enqueue(services =>
            services.GetRequiredService<TJob>().ExecuteAsync(payload, CancellationToken.None));

    /// Runs everything queued, and whatever those jobs queue themselves. One scope per job, like Hangfire.
    public async Task RunAllAsync(IServiceProvider root)
    {
        while (_jobs.TryDequeue(out var job))
        {
            await using var scope = root.CreateAsyncScope();
            await job(scope.ServiceProvider);
        }
    }
}