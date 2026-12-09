using App.Application.Common.Exceptions;
using App.Application.Common.Messaging;
using App.Application.Features.Auth.Emails;
using App.Application.Features.Auth.Guests;
using App.Domain.Users;
using FluentValidation;

namespace App.Application.Features.Auth.Registration;

public sealed record VerifyEmailCommand(string Token, string? GuestRefreshToken = null) : IRequest<AuthSession>;

internal sealed class VerifyEmailValidator : AbstractValidator<VerifyEmailCommand>
{
    public VerifyEmailValidator() =>
        RuleFor(x => x.Token).NotEmpty().MaximumLength(OneTimeToken.MaxLength);
}

/// The link reached the inbox, so the address is proven: mark it and sign the user in.
internal sealed class VerifyEmailHandler(
    IUserTokenRepository tokens,
    IUserRepository users,
    SessionIssuer sessions,
    GuestAdoption guests,
    AccountMailer mail,
    TimeProvider time) : IRequestHandler<VerifyEmailCommand, AuthSession>
{
    public async Task<AuthSession> Handle(VerifyEmailCommand request, CancellationToken ct)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var token = await tokens.FindUsableAsync(OneTimeToken.Hash(request.Token), UserTokenPurpose.EmailVerification,
            now, ct);
        // Of two clicks racing with the same link, only one gets through.
        if (token is null || !await tokens.TryMarkUsedAsync(token.Id, now, ct))
            throw new BadRequestException("invalid_token");

        var user = await users.GetByIdAsync(token.UserId, ct) ?? throw new BadRequestException("invalid_token");
        SignInRules.Admit(user, now, mail);
        await guests.AdoptAsync(request.GuestRefreshToken, user, ct);

        user.EmailVerifiedAt ??= now;
        return await sessions.IssueAsync(user, Guid.CreateVersion7(), ct); // also saves the user
    }
}