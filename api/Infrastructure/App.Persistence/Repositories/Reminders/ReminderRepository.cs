using App.Application.Common.Models;
using App.Application.Features.Reminders;
using App.Domain.Reminders;
using Microsoft.EntityFrameworkCore;

namespace App.Persistence.Repositories.Reminders;

internal sealed class ReminderRepository(AppDbContext db) : Repository<Reminder>(db), IReminderRepository
{
    public Task<Reminder?> GetOwnedAsync(Guid userId, Guid id, CancellationToken ct) =>
        Set.FirstOrDefaultAsync(r => r.UserId == userId && r.Id == id, ct);

    public Task<PagedResult<Reminder>> ListOwnedAsync(Guid userId, ReminderStatus? status, string? tag, int page,
        int perPage, CancellationToken ct)
    {
        var query = Set.AsNoTracking().Where(r => r.UserId == userId);
        if (status is not null)
            query = query.Where(r => r.Status == status);

        // Many-to-many in a query: walk Reminder -> ReminderTag -> Tag with two joins.
        // A user's tag names are unique, so a reminder can match at most once (no duplicates).
        if (tag is not null)
            query =
                from r in query
                join rt in Db.ReminderTags on r.Id equals rt.ReminderId
                join t in Db.Tags on rt.TagId equals t.Id
                where t.Name == tag
                select r;

        // No async: the paging Task is handed back as it is.
        return query
            .OrderBy(r => r.RemindAt)
            .ThenBy(r => r.Id) // equal RemindAt values: a fixed order, so pages never overlap
            .ToPagedResultAsync(page, perPage, ct);
    }

    // The query filter hides deleted rows everywhere; the trash switches it off on purpose.
    // Switching it off does not flip it: "r.IsDeleted" has to be written by hand.
    // IgnoreQueryFilters() switches off ALL filters; fine while soft delete is the only one.
    public Task<Reminder?> GetOwnedDeletedAsync(Guid userId, Guid id, CancellationToken ct) =>
        Set.IgnoreQueryFilters().FirstOrDefaultAsync(r => r.UserId == userId && r.Id == id && r.IsDeleted, ct);

    public Task<PagedResult<Reminder>>
        ListOwnedDeletedAsync(Guid userId, int page, int perPage, CancellationToken ct) =>
        Set.AsNoTracking().IgnoreQueryFilters()
            .Where(r => r.UserId == userId && r.IsDeleted)
            .OrderByDescending(r => r.DeletedAt)
            .ThenBy(r => r.Id)
            .ToPagedResultAsync(page, perPage, ct);

    public Task ReassignAsync(Guid fromUserId, Guid toUserId, string fromUrlPrefix, string toUrlPrefix,
        CancellationToken ct) =>
        Set.IgnoreQueryFilters() // the trash moves too
            .Where(r => r.UserId == fromUserId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(r => r.UserId, toUserId)
                .SetProperty(r => r.ImageUrl,
                    r => r.ImageUrl == null ? null : r.ImageUrl.Replace(fromUrlPrefix, toUrlPrefix)), ct);


    public async Task<IReadOnlyDictionary<Guid, IReadOnlyList<string>>> GetTagNamesAsync(
        IReadOnlyCollection<Guid> reminderIds, CancellationToken ct)
    {
        var rows = await (
                from rt in Db.ReminderTags
                join t in Db.Tags on rt.TagId equals t.Id
                where reminderIds.Contains(rt.ReminderId)
                orderby t.Name
                select new { rt.ReminderId, t.Name })
            .ToListAsync(ct);

        return rows
            .GroupBy(x => x.ReminderId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<string>)g.Select(x => x.Name).ToList());
    }

    public async Task SetTagsAsync(Guid reminderId, IReadOnlyCollection<Guid> tagIds, CancellationToken ct)
    {
        var current = await Db.ReminderTags.Where(rt => rt.ReminderId == reminderId).ToListAsync(ct);

        Db.ReminderTags.RemoveRange(current.Where(rt => !tagIds.Contains(rt.TagId)));
        Db.ReminderTags.AddRange(tagIds
            .Where(tagId => current.All(rt => rt.TagId != tagId))
            .Select(tagId => new ReminderTag { ReminderId = reminderId, TagId = tagId }));
    }

    // Raw SQL, because LINQ cannot say "FOR UPDATE SKIP LOCKED". In ONE round trip it
    // finds the due rows (through IX_Reminders_Due), locks them, marks them Triggered and returns them.
    // SKIP LOCKED: a second API instance running the same query at the same moment skips
    // the rows this one has locked instead of waiting, so nothing is sent twice.
    // Raw SQL ignores query filters and interceptors: hence NOT "IsDeleted" and "UpdatedAt" by hand.
    public async Task<IReadOnlyList<DueReminder>> ClaimDueAsync(DateTime now, int batchSize, CancellationToken ct) =>
        await Db.Database.SqlQuery<DueReminder>($"""
                                                 UPDATE "Reminders"
                                                 SET "Status" = 'Triggered', "UpdatedAt" = {now}
                                                 WHERE "Id" IN (
                                                     SELECT "Id" FROM "Reminders"
                                                     WHERE "Status" = 'Pending' AND NOT "IsDeleted" AND "RemindAt" <= {now}
                                                     ORDER BY "RemindAt"
                                                     LIMIT {batchSize}
                                                     FOR UPDATE SKIP LOCKED)
                                                 RETURNING "Id", "UserId", "Title", "RemindAt"
                                                 """).ToListAsync(ct);
}