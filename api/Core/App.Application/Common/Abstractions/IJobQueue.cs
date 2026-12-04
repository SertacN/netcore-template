namespace App.Application.Common.Abstractions;

/// A unit of background work. Must be idempotent: a failed job is retried.
public interface IBackgroundJob<TPayload>
{
    Task ExecuteAsync(TPayload payload, CancellationToken ct);
}

public interface IJobQueue
{
    /// Enqueue only AFTER SaveChangesAsync: the job must never see an id that is not saved yet.
    void Enqueue<TJob, TPayload>(TPayload payload) where TJob : IBackgroundJob<TPayload>;
}