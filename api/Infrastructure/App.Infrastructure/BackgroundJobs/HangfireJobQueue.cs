using App.Application.Common.Abstractions;
using Hangfire;

namespace App.Infrastructure.BackgroundJobs;

internal sealed class HangfireJobQueue(IBackgroundJobClient client) : IJobQueue
{
    // Hangfire stores the job type, the method and the payload (as JSON) in PostgreSQL.
    // A worker later creates TJob from DI and calls ExecuteAsync with that payload.
    public void Enqueue<TJob, TPayload>(TPayload payload) where TJob : IBackgroundJob<TPayload> =>
        client.Enqueue<TJob>(job => job.ExecuteAsync(payload, CancellationToken.None));
}