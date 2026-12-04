namespace App.Application.Common.Abstractions;

/// A file a row pointed at: its owner (the storage scope) and its URL.
public sealed record StoredFile(Guid OwnerId, string Url);

public sealed record TrashPurgeResult(int Rows, IReadOnlyList<StoredFile> Files);

/// Empties the trash of EVERY ISoftDeletable entity at once (Bölüm 12).
public interface ITrashPurger
{
    /// Deletes for good the rows deleted before the cutoff and returns the files they pointed at.
    Task<TrashPurgeResult> PurgeAsync(DateTime cutoff, int batchSize, CancellationToken ct);
}