using App.Application.Common.Abstractions;
using App.Domain.Users;

namespace App.Application.Features.Auth;

/// The bulk methods below run immediately against the database,
/// without waiting for SaveChangesAsync.
public interface IRefreshTokenRepository : IRepository<RefreshToken>
{
    /// Atomically marks the token as used. True only for the ONE caller that won the race.
    Task<bool> TryMarkUsedAsync(Guid tokenId, DateTime now, CancellationToken ct);

    Task RevokeFamilyAsync(Guid familyId, DateTime now, CancellationToken ct);
    Task RevokeAllForUserAsync(Guid userId, DateTime now, CancellationToken ct);
    Task DeleteExpiredAsync(Guid userId, DateTime now, CancellationToken ct);
}