using App.Application.Features.Reminders;
using App.Domain.Reminders;
using Microsoft.EntityFrameworkCore;

namespace App.Persistence.Repositories.Reminders;

internal sealed class TagRepository(AppDbContext db) : Repository<Tag>(db), ITagRepository
{
    public Task<List<Tag>> GetByNamesAsync(Guid userId, IReadOnlyCollection<string> names, CancellationToken ct) =>
        Set.Where(t => t.UserId == userId && names.Contains(t.Name)).ToListAsync(ct);

    public async Task ReassignAsync(Guid fromUserId, Guid toUserId, CancellationToken ct)
    {
        // 1. A tag the other user has too ("work" and "work"): its links move to their tag.
        //    Raw SQL: an UPDATE joined to another table has no LINQ form.
        await Db.Database.ExecuteSqlAsync($"""
                                           UPDATE "ReminderTags" AS rt SET "TagId" = mine."Id"
                                           FROM "Tags" AS theirs
                                           JOIN "Tags" AS mine ON mine."Name" = theirs."Name" AND mine."UserId" = {toUserId}
                                           WHERE rt."TagId" = theirs."Id" AND theirs."UserId" = {fromUserId}
                                           """, ct);

        // 2. Those tags are empty duplicates now.
        await Set.Where(t => t.UserId == fromUserId && Set.Any(m => m.UserId == toUserId && m.Name == t.Name))
            .ExecuteDeleteAsync(ct);

        // 3. The rest simply change owner.
        await Set.Where(t => t.UserId == fromUserId)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.UserId, toUserId), ct);
    }
}