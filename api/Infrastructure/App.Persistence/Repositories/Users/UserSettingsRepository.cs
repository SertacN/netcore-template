using App.Application.Features.Settings;
using App.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace App.Persistence.Repositories.Users;

internal sealed class UserSettingsRepository(AppDbContext db) : Repository<UserSettings>(db), IUserSettingsRepository
{
    public Task<UserSettings?> GetByUserIdAsync(Guid userId, CancellationToken ct) =>
        Set.FirstOrDefaultAsync(u => u.UserId == userId, ct);

    public Task ReassignIfMissingAsync(Guid fromUserId, Guid toUserId, CancellationToken ct) =>
        Set.Where(u => u.UserId == fromUserId && !Set.Any(mine => mine.UserId == toUserId))
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.UserId, toUserId), ct);
}