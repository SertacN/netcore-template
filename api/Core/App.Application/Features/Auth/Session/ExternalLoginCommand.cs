using App.Application.Common.Abstractions;
using App.Application.Common.Exceptions;
using App.Application.Common.Messaging;
using App.Application.Features.Auth.Emails;
using App.Application.Features.Auth.Guests;
using App.Domain.Users;
using FluentValidation;

namespace App.Application.Features.Auth.Session;

/// Name / Surname: only for a first sign-in when the provider did not send them
/// (Apple gives the name to the app once, and never puts it in the token).
public sealed record ExternalLoginCommand(
    LoginProvider Provider,
    string IdToken,
    string? Name = null,
    string? Surname = null,
    string? GuestRefreshToken = null) : IRequest<AuthSession>;

internal sealed class ExternalLoginValidator : AbstractValidator<ExternalLoginCommand>
{
    public ExternalLoginValidator()
    {
        RuleFor(x => x.Provider).IsInEnum();
        RuleFor(x => x.IdToken).NotEmpty().MaximumLength(4096);
        RuleFor(x => x.Name).MaximumLength(User.NameMaxLength);
        RuleFor(x => x.Surname).MaximumLength(User.NameMaxLength);
    }
}

internal sealed class ExternalLoginHandler(
    IExternalIdentityVerifier verifier,
    IExternalLoginRepository logins,
    IUserRepository users,
    IUserTokenRepository tokens,
    SessionIssuer sessions,
    GuestAdoption guests,
    AccountMailer mail,
    TimeProvider time) : IRequestHandler<ExternalLoginCommand, AuthSession>
{
    public async Task<AuthSession> Handle(ExternalLoginCommand request, CancellationToken ct)
    {
        var identity = await verifier.VerifyAsync(request.Provider, request.IdToken, ct) ??
                       throw new UnauthorizedException("invalid_external_token");

        // 1. This Google / Apple account is linked already: its user signs in.
        var link = await logins.FindAsync(request.Provider, identity.Subject, ct);
        var user = link is null
            ? await LinkAsync(request, identity, ct)
            : await users.GetByIdAsync(link.UserId, ct) ?? throw new UnauthorizedException("invalid_external_token");

        SignInRules.Admit(user, time.GetUtcNow().UtcDateTime, mail);
        await guests.AdoptAsync(request.GuestRefreshToken, user, ct);
        return await sessions.IssueAsync(user, Guid.CreateVersion7(), ct); // also saves the new rows
    }

    private async Task<User> LinkAsync(ExternalLoginCommand request, ExternalIdentity identity, CancellationToken ct)
    {
        // Only an address the provider vouches for may be matched against our accounts.
        if (identity.Email is null || !identity.EmailVerified)
            throw new BadRequestException("external_email_not_verified");

        var email = identity.Email.Trim().ToLowerInvariant();
        var now = time.GetUtcNow().UtcDateTime;
        var user = await users.GetByEmailAsync(email, ct);

        if (user is null)
        {
            // 2. Nobody has this address: a new account, confirmed, without a password.
            // The name is optional: whatever the provider (or the app, for Apple) gives, or nothing.
            var name = request.Name ?? identity.GivenName;
            var surname = request.Surname ?? identity.FamilyName;
            user = new User
            {
                Email = email,
                Name = string.IsNullOrWhiteSpace(name) ? null : name.Trim(),
                Surname = string.IsNullOrWhiteSpace(surname) ? null : surname.Trim(),
                EmailVerifiedAt = now,
            };
            users.Add(user);
        }
        else if (user.EmailVerifiedAt is null)
        {
            // 3. An unconfirmed account with this address. Whoever chose its password never proved
            //    the address, so that password must not survive: the takeover hole closes here.
            user.PasswordHash = null;
            user.EmailVerifiedAt = now;
            await tokens.InvalidateAllAsync(user.Id, UserTokenPurpose.EmailVerification, now, ct);
        }
        // 4. A confirmed account with this address: both sides proved the same inbox. Link them.

        logins.Add(new ExternalLogin
        {
            UserId = user.Id,
            Provider = request.Provider,
            ProviderUserId = identity.Subject,
            Email = email,
        });
        return user;
    }
}