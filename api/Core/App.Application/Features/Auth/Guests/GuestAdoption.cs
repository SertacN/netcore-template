using App.Application.Common.Abstractions;
using App.Application.Common.Guests;
using App.Domain.Users;

namespace App.Application.Features.Auth.Guests;

/// Called by every sign-in that proves an identity. If the request carries this device's
/// guest session, the guest's data moves into the account and the guest goes.
public sealed class GuestAdoption(
    ITokenService tokens,
    IRefreshTokenRepository refreshTokens,
    IUserRepository users,
    IEnumerable<IGuestMerger> mergers,
    IFileStorage storage,
    IUnitOfWork unitOfWork,
    TimeProvider time)
{
    public async Task AdoptAsync(string? guestRefreshToken, User user, CancellationToken ct)
    {
        var guestId = await FindGuestAsync(guestRefreshToken, ct);
        if (guestId is null || guestId == user.Id)
            return;

        // The rows below will point at the account: a brand-new one (Google, Apple) must exist first.
        await unitOfWork.SaveChangesAsync(ct);

        foreach (var merger in mergers)
            await merger.MergeAsync(guestId.Value, user.Id, ct);
        await storage.MoveScopeAsync(guestId.Value.ToString(), user.Id.ToString(), ct);

        // Last, so a failure above leaves the guest in place: the next sign-in finishes the job.
        // Whatever no merger moved goes with it (cascade): its sessions, tokens...
        await users.DeleteGuestAsync(guestId.Value, ct);
    }

    // Only the guest's CURRENT refresh token counts: unused, not revoked, not expired.
    private async Task<Guid?> FindGuestAsync(string? token, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(token))
            return null;

        var claims = await tokens.ReadRefreshTokenAsync(token);
        if (claims is null)
            return null;

        var row = await refreshTokens.GetByIdAsync(claims.TokenId, ct);
        if (row is not { UsedAt: null, RevokedAt: null } || row.UserId != claims.UserId
                                                         || row.ExpiresAt <= time.GetUtcNow().UtcDateTime)
            return null;

        var guest = await users.GetByIdAsync(claims.UserId, ct);
        return guest is { IsGuest: true } ? guest.Id : null;
    }
}