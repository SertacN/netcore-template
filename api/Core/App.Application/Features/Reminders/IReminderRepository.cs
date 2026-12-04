using App.Application.Common.Abstractions;
using App.Application.Common.Models;
using App.Domain.Reminders;

namespace App.Application.Features.Reminders;

public interface IReminderRepository : IRepository<Reminder>
{
    /// Ownership is part of the query: someone else's row is simply "not found".
    Task<Reminder?> GetOwnedAsync(Guid userId, Guid id, CancellationToken ct);

    Task<PagedResult<Reminder>> ListOwnedAsync(Guid userId, ReminderStatus? status, string? tag, int page, int perPage,
        CancellationToken ct);

    /// The trash: only deleted rows, which every other query hides.
    Task<Reminder?> GetOwnedDeletedAsync(Guid userId, Guid id, CancellationToken ct);

    Task<PagedResult<Reminder>> ListOwnedDeletedAsync(Guid userId, int page, int perPage, CancellationToken ct);

    /// Runs immediately. Moves every reminder of one user (the trash too) to another and
    /// rewrites their image URLs from one storage folder to the other.
    Task ReassignAsync(Guid fromUserId, Guid toUserId, string fromUrlPrefix, string toUrlPrefix, CancellationToken ct);

    /// The tag names of several reminders in ONE query (a whole page at once, not one query per row).
    Task<IReadOnlyDictionary<Guid, IReadOnlyList<string>>> GetTagNamesAsync(IReadOnlyCollection<Guid> reminderIds,
        CancellationToken ct);

    /// Makes the reminder's tags exactly these. Tracked: written by the next SaveChangesAsync.
    Task SetTagsAsync(Guid reminderId, IReadOnlyCollection<Guid> tagIds, CancellationToken ct);

    /// Runs immediately: marks up to batchSize due reminders as Triggered and returns them.
    /// Safe with several API instances: each reminder is claimed by exactly one of them.
    Task<IReadOnlyList<DueReminder>> ClaimDueAsync(DateTime now, int batchSize, CancellationToken ct);
}