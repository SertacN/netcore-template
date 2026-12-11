using App.Application.Common.Abstractions;

namespace App.Application.Features.Auth.Lifecycle;

public sealed record DeleteUserFilesPayload(Guid UserId);

/// Every upload of a user lives in one folder named after their id: the whole folder goes.
/// Idempotent: on a retry the folder may already be gone, which is fine.
public sealed class DeleteUserFilesJob(IFileStorage storage) : IBackgroundJob<DeleteUserFilesPayload>
{
    public Task ExecuteAsync(DeleteUserFilesPayload payload, CancellationToken ct) =>
        storage.DeleteScopeAsync(payload.UserId.ToString(), ct);
}