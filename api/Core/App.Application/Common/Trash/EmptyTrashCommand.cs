using App.Application.Common.Abstractions;
using App.Application.Common.Messaging;
using App.Domain.Common;

namespace App.Application.Common.Trash;

/// Deletes for good what has been in the trash for longer than SoftDelete.Retention, in EVERY
/// table whose entity is ISoftDeletable. Returns how many rows went.
public sealed record EmptyTrashCommand : IRequest<int>;

internal sealed class EmptyTrashHandler(ITrashPurger purger, IFileStorage storage, TimeProvider time)
    : IRequestHandler<EmptyTrashCommand, int>
{
    // Per table with files; the rest waits for the next hour.
    private const int BatchSize = 500;

    public async Task<int> Handle(EmptyTrashCommand request, CancellationToken ct)
    {
        var result = await purger.PurgeAsync(time.GetUtcNow().UtcDateTime - SoftDelete.Retention, BatchSize, ct);

        // After the rows: a failed file delete leaves an orphan file, never a row without its file.
        foreach (var file in result.Files)
            await storage.DeleteAsync(file.OwnerId.ToString(), file.Url, ct);

        return result.Rows;
    }
}