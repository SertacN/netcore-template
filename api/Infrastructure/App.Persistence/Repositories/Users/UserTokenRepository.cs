using App.Application.Features.Auth;
using App.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace App.Persistence.Repositories.Users;

internal sealed class UserTokenRepository(AppDbContext db) : Repository<UserToken>(db), IUserTokenRepository
{
    public Task<UserToken?> FindUsableAsync(string tokenHash, UserTokenPurpose purpose, DateTime now,
        CancellationToken ct) =>
        Set.FirstOrDefaultAsync(
            t => t.TokenHash == tokenHash && t.Purpose == purpose && t.UsedAt == null && t.ExpiresAt > now, ct);

    // The same trick as refresh tokens: UPDATE ... WHERE "UsedAt" IS NULL lets exactly one caller win.
    public async Task<bool> TryMarkUsedAsync(Guid tokenId, DateTime now, CancellationToken ct) =>
        await Set.Where(t => t.Id == tokenId && t.UsedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.UsedAt, (DateTime?)now), ct) == 1;

    public Task InvalidateAllAsync(Guid userId, UserTokenPurpose purpose, DateTime now, CancellationToken ct) =>
        Set.Where(t => t.UserId == userId && t.Purpose == purpose && t.UsedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.UsedAt, (DateTime?)now), ct);

    public Task<int> DeleteExpiredAsync(DateTime now, CancellationToken ct) =>
        Set.Where(t => t.ExpiresAt < now).ExecuteDeleteAsync(ct);
}