using App.Application.Common.Notifications;
using App.Domain.Notifications;
using Microsoft.EntityFrameworkCore;

namespace App.Persistence.Repositories.Notifications;

internal sealed class PushDeviceRepository(AppDbContext db) : Repository<PushDevice>(db), IPushDeviceRepository
{
    public Task<PushDevice?> GetByTokenAsync(string provider, string token, CancellationToken ct) =>
        Set.FirstOrDefaultAsync(p => p.Provider == provider && p.Token == token, ct);

    public Task<PushDevice?> GetOwnedAsync(Guid userId, Guid id, CancellationToken ct) =>
        Set.FirstOrDefaultAsync(p => p.UserId == userId && p.Id == id, ct);

    public Task<List<PushDevice>> ListForUserAsync(Guid userId, CancellationToken ct) =>
        Set.Where(p => p.UserId == userId).ToListAsync(ct);

    public Task<bool> AnyForUserAsync(Guid userId, CancellationToken ct) =>
        Set.AnyAsync(p => p.UserId == userId, ct);

    public Task ReassignAsync(Guid fromUserId, Guid toUserId, CancellationToken ct) =>
        Set.Where(p => p.UserId == fromUserId).ExecuteUpdateAsync(s => s.SetProperty(p => p.UserId, toUserId), ct);
}