using App.Application.Common.Exceptions;
using App.Application.Common.Messaging;
using App.Domain.Users;
using FluentValidation;

namespace App.Application.Features.Auth.Lifecycle;

public sealed record ReactivateAccountCommand(string Token) : IRequest<AuthSession>;

internal sealed class ReactivateAccountValidator : AbstractValidator<ReactivateAccountCommand>
{
    public ReactivateAccountValidator() => RuleFor(x => x.Token).NotEmpty().MaximumLength(OneTimeToken.MaxLength);
}

/// The user proved it twice: the password (or Google / Apple) when the mail was sent, and
/// the inbox now. That is enough to end a dated suspension early.
internal sealed class ReactivateAccountHandler(
    IUserTokenRepository tokens,
    IUserRepository users,
    SessionIssuer sessions,
    TimeProvider time)
    : IRequestHandler<ReactivateAccountCommand, AuthSession>
{
    public async Task<AuthSession> Handle(ReactivateAccountCommand request, CancellationToken ct)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var token = await tokens.FindUsableAsync(
            OneTimeToken.Hash(request.Token), UserTokenPurpose.AccountReactivation, now, ct);
        if (token is null || !await tokens.TryMarkUsedAsync(token.Id, now, ct))
            throw new BadRequestException("invalid_token");

        var user = await users.GetByIdAsync(token.UserId, ct) ?? throw new BadRequestException("invalid_token");
        user.SuspendedAt = null;
        user.SuspendedUntil = null;
        return await sessions.IssueAsync(user, Guid.CreateVersion7(), ct); // also saves the user
    }
}