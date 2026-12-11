using App.Application.Common.Abstractions;
using App.Application.Common.Exceptions;
using App.Application.Common.Messaging;

namespace App.Application.Features.Auth.Lifecycle;

/// Until null: suspended until the user signs in again. A date: no sign-in before it.
public sealed record SuspendAccountCommand(Guid UserId, DateTimeOffset? Until) : IRequest<Unit>;

internal sealed class SuspendAccountHandler(
    IUserRepository users,
    IRefreshTokenRepository refreshTokens,
    IUnitOfWork unitOfWork,
    TimeProvider time) : IRequestHandler<SuspendAccountCommand, Unit>
{
    // Nobody can lock themselves out for years by a typo in the year field.
    private static readonly TimeSpan MaxSuspension = TimeSpan.FromDays(365);

    public async Task<Unit> Handle(SuspendAccountCommand request, CancellationToken ct)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var until = request.Until?.UtcDateTime;

        if (until <= now)
            throw new BadRequestException("suspend_until_in_past");
        if (until > now + MaxSuspension)
            throw new BadRequestException("suspend_until_too_far");

        var user = await users.GetByIdAsync(request.UserId, ct) ?? throw new UnauthorizedException("unauthorized");
        user.SuspendedAt = now;
        user.SuspendedUntil = until;
        await unitOfWork.SaveChangesAsync(ct);

        // Every device is signed out. While suspended, no notification goes out (Notifier).
        await refreshTokens.RevokeAllForUserAsync(user.Id, now, ct);
        return Unit.Value;
    }
}