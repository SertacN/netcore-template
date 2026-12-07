using App.Application.Features.Auth;
using App.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace App.Persistence.Repositories.Users;

internal sealed class RefreshTokenRepository(AppDbContext db) : Repository<RefreshToken>(db), IRefreshTokenRepository
{
    // A single UPDATE ... WHERE used_at IS NULL: of two requests racing with the
    // same token, the database lets exactly one of them change the row.
    public async Task<bool> TryMarkUsedAsync(Guid tokenId, DateTime now, CancellationToken ct) =>
        await Set.Where(r => r.Id == tokenId && r.UsedAt == null && r.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.UsedAt, (DateTime?)now), ct) == 1;

    public Task RevokeFamilyAsync(Guid familyId, DateTime now, CancellationToken ct) =>
        Set.Where(r => r.FamilyId == familyId && r.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.RevokedAt, (DateTime?)now), ct);

    public Task RevokeAllForUserAsync(Guid userId, DateTime now, CancellationToken ct) =>
        Set.Where(r => r.UserId == userId && r.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.RevokedAt, (DateTime?)now), ct);

    public Task DeleteExpiredAsync(Guid userId, DateTime now, CancellationToken ct) =>
        Set.Where(r => r.UserId == userId && r.ExpiresAt < now)
            .ExecuteDeleteAsync(ct);
}