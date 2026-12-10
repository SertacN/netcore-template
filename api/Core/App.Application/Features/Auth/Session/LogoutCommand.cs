using App.Application.Common.Abstractions;
using App.Application.Common.Messaging;

namespace App.Application.Features.Auth.Session;

public sealed record LogoutCommand(string? RefreshToken) : IRequest<Unit>;

/// Idempotent: a missing or invalid token simply means there is nothing to revoke.
internal sealed class LogoutHandler(ITokenService tokens, IRefreshTokenRepository refreshTokens, TimeProvider time)
    : IRequestHandler<LogoutCommand, Unit>
{
    public async Task<Unit> Handle(LogoutCommand request, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(request.RefreshToken))
            return Unit.Value;

        var claims = await tokens.ReadRefreshTokenAsync(request.RefreshToken);
        if (claims is null)
            return Unit.Value;

        var row = await refreshTokens.GetByIdAsync(claims.TokenId, ct);
        if (row is not null)
            await refreshTokens.RevokeFamilyAsync(row.FamilyId, time.GetUtcNow().UtcDateTime, ct);

        return Unit.Value;
    }
}