using App.Application.Common.Abstractions;
using App.Domain.Users;

namespace App.Application.Features.Auth;

public sealed class SessionIssuer(
    IRefreshTokenRepository refreshTokens,
    ITokenService tokens,
    IUnitOfWork unitOfWork,
    TimeProvider time)
{
    /// Opens one refresh-token row and signs a fresh pair. Also saves whatever the caller
    /// changed before (a new user, a new password) in the same transaction.
    public async Task<AuthSession> IssueAsync(User user, Guid familyId, CancellationToken ct)
    {
        var now = time.GetUtcNow().UtcDateTime;

        // "Seen": at most one write a day, riding on the save below. Stale guests are judged by it.
        if (user.LastSeenAt is null || now - user.LastSeenAt > TimeSpan.FromDays(1))
            user.LastSeenAt = now;

        var row = new RefreshToken
        {
            UserId = user.Id,
            FamilyId = familyId,
            ExpiresAt = now + tokens.RefreshTokenLifetimeFor(user),
        };
        refreshTokens.Add(row);
        await unitOfWork.SaveChangesAsync(ct);

        return new AuthSession(UserDto.From(user), tokens.CreateAccessToken(user),
            tokens.CreateRefreshToken(user, row.Id));
    }
}