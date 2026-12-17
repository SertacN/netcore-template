using App.Application.Common.Abstractions;
using App.Application.Common.Guests;

namespace App.Application.Features.Reminders;

internal sealed class RemindersGuestMerger(ITagRepository tags, IReminderRepository reminders, IFileStorage storage)
    : IGuestMerger
{
    public async Task MergeAsync(Guid guestId, Guid userId, CancellationToken ct)
    {
        // Tags first: the reminders' links follow them.
        await tags.ReassignAsync(guestId, userId, ct);
        await reminders.ReassignAsync(
            guestId, userId, storage.UrlPrefix(guestId.ToString()), storage.UrlPrefix(userId.ToString()), ct);
    }
}