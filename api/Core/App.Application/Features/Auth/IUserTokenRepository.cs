using App.Application.Common.Abstractions;
using App.Domain.Users;

namespace App.Application.Features.Auth;

public interface IUserTokenRepository : IRepository<UserToken>
{
    /// An unused, unexpired token of this purpose with this hash; null otherwise.
    Task<UserToken?> FindUsableAsync(string tokenHash, UserTokenPurpose purpose, DateTime now, CancellationToken ct);

    /// Runs immediately. True only for the ONE caller that won the race (two clicks on one link).
    Task<bool> TryMarkUsedAsync(Guid tokenId, DateTime now, CancellationToken ct);

    /// Runs immediately: every still-open link of this purpose stops working.
    Task InvalidateAllAsync(Guid userId, UserTokenPurpose purpose, DateTime now, CancellationToken ct);

    /// Runs immediately: removes links that can no longer be used anyway.
    Task<int> DeleteExpiredAsync(DateTime now, CancellationToken ct);
}