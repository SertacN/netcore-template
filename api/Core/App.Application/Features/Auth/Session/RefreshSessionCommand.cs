using App.Application.Common.Abstractions;
using App.Application.Common.Exceptions;
using App.Application.Common.Messaging;
using FluentValidation;

namespace App.Application.Features.Auth.Session;

public sealed record RefreshSessionCommand(string RefreshToken) : IRequest<AuthSession>;

internal sealed class RefreshSessionValidator : AbstractValidator<RefreshSessionCommand>
{
    public RefreshSessionValidator() => RuleFor(x => x.RefreshToken).NotEmpty();
}

/// Rotation + reuse detection. Every refresh burns the old token and issues a new pair.
/// A token that comes back after it was spent is treated as stolen: the whole session dies.
internal sealed class RefreshSessionHandler(
    ITokenService tokens,
    IUserRepository users,
    IRefreshTokenRepository refreshTokens,
    SessionIssuer sessions,
    TimeProvider time)
    : IRequestHandler<RefreshSessionCommand, AuthSession>
{
    // A replay this soon after use is a race (a second tab, a retried request), not theft.
    private static readonly TimeSpan ReuseGrace = TimeSpan.FromSeconds(10);

    public async Task<AuthSession> Handle(RefreshSessionCommand request, CancellationToken ct)
    {
        var claims = await tokens.ReadRefreshTokenAsync(request.RefreshToken) ?? throw Invalid();
        var now = time.GetUtcNow().UtcDateTime;

        // 1. Claim the token. Of two requests racing with it, exactly one wins.
        var claimed = await refreshTokens.TryMarkUsedAsync(claims.TokenId, now, ct);

        var user = await users.GetByIdAsync(claims.UserId, ct);
        var row = await refreshTokens.GetByIdAsync(claims.TokenId, ct);
        if (user is null || !user.IsActive(now) || row is null || row.UserId != user.Id)
            throw Invalid();

        if (!claimed)
        {
            // 2. Already spent, but only seconds ago: a race. Continue the same session.
            if (row.RevokedAt is null && row.UsedAt is not null && row.ExpiresAt > now
                && now - row.UsedAt.Value <= ReuseGrace)
                return await sessions.IssueAsync(user, row.FamilyId, ct);

            // 3. Spent long ago, or revoked: someone is replaying it. End the whole session.
            await refreshTokens.RevokeFamilyAsync(row.FamilyId, now, ct);
            throw Invalid();
        }

        if (row.ExpiresAt <= now)
            throw Invalid();

        // 4. The normal path: a fresh pair in the same family.
        return await sessions.IssueAsync(user, row.FamilyId, ct);
    }

    private static UnauthorizedException Invalid() => new("invalid_refresh_token");
}