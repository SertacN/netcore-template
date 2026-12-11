using App.Application.Common.Abstractions;
using App.Application.Common.Exceptions;
using App.Application.Common.Messaging;
using App.Application.Features.Auth.Emails;
using App.Domain.Users;
using FluentValidation;

namespace App.Application.Features.Auth.Lifecycle;

/// The user proves once more that it is really them: the password, or, without one, a fresh
/// Google / Apple ID token. A stolen session alone must not be enough to erase an account.
public sealed record DeleteAccountCommand(Guid UserId, string? Password, LoginProvider? Provider, string? IdToken)
    : IRequest<Unit>;

internal sealed class DeleteAccountValidator : AbstractValidator<DeleteAccountCommand>
{
    public DeleteAccountValidator()
    {
        RuleFor(x => x.Provider).IsInEnum().When(x => x.Provider is not null);
        RuleFor(x => x.IdToken).MaximumLength(4096);
    }
}

/// Starts the 30 days: the account closes now and is deleted for good when they are over
/// (CleanUpAccountsCommand), unless the user signs in before then (SignInRules).
internal sealed class DeleteAccountHandler(
    IUserRepository users,
    IExternalLoginRepository logins,
    IExternalIdentityVerifier verifier,
    IPasswordHasher hasher,
    IRefreshTokenRepository refreshTokens,
    IUnitOfWork unitOfWork,
    IJobQueue jobs,
    AccountMailer mail,
    TimeProvider time)
    : IRequestHandler<DeleteAccountCommand, Unit>
{
    public async Task<Unit> Handle(DeleteAccountCommand request, CancellationToken ct)
    {
        var user = await users.GetByIdAsync(request.UserId, ct) ?? throw new UnauthorizedException("unauthorized");

        // A guest has nothing to confirm with and no way back in: gone at once, files too.
        if (user.IsGuest)
        {
            await users.DeleteGuestAsync(user.Id, ct);
            jobs.Enqueue<DeleteUserFilesJob, DeleteUserFilesPayload>(new(user.Id));
            return Unit.Value;
        }

        if (!await IsConfirmedAsync(user, request, ct))
            throw new BadRequestException("confirmation_failed");

        var now = time.GetUtcNow().UtcDateTime;
        user.DeletionRequestedAt = now;
        user.SuspendedAt = null; // a dated suspension must not stop them from changing their mind
        user.SuspendedUntil = null;
        await unitOfWork.SaveChangesAsync(ct);

        await refreshTokens.RevokeAllForUserAsync(user.Id, now, ct); // every device signs out
        // Tells the owner the date, and warns them if it was not them.
        mail.Send(user.Id, AccountEmail.DeletionScheduled);
        return Unit.Value;
    }

    private async Task<bool> IsConfirmedAsync(User user, DeleteAccountCommand request, CancellationToken ct)
    {
        if (user.PasswordHash is not null)
            return hasher.Verify(request.Password ?? "", user.PasswordHash);

        if (request.Provider is not { } provider || string.IsNullOrEmpty(request.IdToken))
            return false;

        // The token must belong to one of THIS user's linked accounts, not just to anyone.
        var identity = await verifier.VerifyAsync(provider, request.IdToken, ct);
        var link = identity is null ? null : await logins.FindAsync(provider, identity.Subject, ct);
        return link?.UserId == user.Id;
    }
}