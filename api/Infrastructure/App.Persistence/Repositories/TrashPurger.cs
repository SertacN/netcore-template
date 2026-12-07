using System.Reflection;
using App.Application.Common.Abstractions;
using App.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace App.Persistence.Repositories;

/// Finds every ISoftDeletable entity in the EF model and empties its trash. A new module's
/// entity is picked up by itself: implementing the interface is all it takes.
internal sealed class TrashPurger(AppDbContext db) : ITrashPurger
{
    private static readonly MethodInfo PurgeTable =
        typeof(TrashPurger).GetMethod(nameof(PurgeTableAsync), BindingFlags.NonPublic | BindingFlags.Instance)!;

    public async Task<TrashPurgeResult> PurgeAsync(DateTime cutoff, int batchSize, CancellationToken ct)
    {
        var entityTypes = db.Model.GetEntityTypes()
            .Select(t => t.ClrType)
            .Where(t => typeof(ISoftDeletable).IsAssignableFrom(t) && typeof(BaseEntity).IsAssignableFrom(t))
            .Distinct();

        var rows = 0;
        var files = new List<StoredFile>();
        foreach (var type in entityTypes)
        {
            // PurgeTableAsync<T> wants T at compile time; the types are known only now: reflection.
            var purge = (Task<int>)PurgeTable.MakeGenericMethod(type).Invoke(this, [cutoff, batchSize, files, ct])!;
            rows += await purge;
        }

        return new TrashPurgeResult(rows, files);
    }

    private async Task<int> PurgeTableAsync<T>(DateTime cutoff, int batchSize, List<StoredFile> files,
        CancellationToken ct)
        where T : BaseEntity, ISoftDeletable
    {
        // The query filter hides exactly the rows we are after: switched off on purpose.
        var expired = db.Set<T>().IgnoreQueryFilters().Where(e => e.IsDeleted && e.DeletedAt < cutoff);

        // No files: ONE delete for the whole table.
        if (!typeof(IHasFiles).IsAssignableFrom(typeof(T)))
            return await expired.ExecuteDeleteAsync(ct);

        // With files: row by row, and each DELETE checks the condition again. A row restored a
        // moment ago is not deleted, so its files are not either.
        var batch = await expired.AsNoTracking().OrderBy(e => e.DeletedAt).Take(batchSize).ToListAsync(ct);
        var deleted = 0;
        foreach (var row in batch)
        {
            if (await expired.Where(e => e.Id == row.Id).ExecuteDeleteAsync(ct) == 0)
                continue;

            var owner = (IHasFiles)row;
            files.AddRange(owner.FileUrls.OfType<string>().Select(url => new StoredFile(owner.UserId, url)));
            deleted++;
        }

        return deleted;
    }
}