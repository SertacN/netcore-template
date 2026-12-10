using App.Application.Common.Abstractions;
using App.Application.Common.Exceptions;
using App.Application.Common.Messaging;
using App.Application.Features.Auth.Emails;
using App.Application.Features.Auth.Guests;
using App.Domain.Users;
using FluentValidation;

namespace App.Application.Features.Auth.Session;

public sealed record LoginCommand(string Email, string Password, string? GuestRefreshToken = null)
    : IRequest<AuthSession>;

internal sealed class LoginValidator : AbstractValidator<LoginCommand>
{
    public LoginValidator()
    {
        RuleFor(x => x.Email).NotEmpty().MaximumLength(User.EmailMaxLength);

        // Not ValidPassword(): an older, shorter password must still sign in. Only the cap.
        RuleFor(x => x.Password).NotEmpty().MaximumLength(PasswordRules.MaxLength);
    }
}

internal sealed class LoginHandler(
    IUserRepository users,
    IRefreshTokenRepository refreshTokens,
    IPasswordHasher hasher,
    SessionIssuer session,
    GuestAdoption guest,
    AccountMailer mail,
    TimeProvider time) : IRequestHandler<LoginCommand, AuthSession>
{
    public async Task<AuthSession> Handle(LoginCommand request, CancellationToken ct)
    {
        var user = await users.GetByEmailAsync(request.Email.Trim().ToLowerInvariant(), ct);
        var now = time.GetUtcNow().UtcDateTime;

        // The same answer, in the same time, for "no such user" and "wrong password".
        var passwordOk = hasher.Verify(request.Password, user?.PasswordHash);
        if (user is null || !passwordOk)
            throw new UnauthorizedException("invalid_credentials");

        // After the password check: only the owner learns that the address still needs confirming.
        if (user.EmailVerifiedAt is null)
            throw new ForbiddenException("email_not_verified");

        SignInRules.Admit(user, now, mail);
        await guest.AdoptAsync(request.GuestRefreshToken, user, ct);

        // Opportunistic cleanup: drop this user's expired token rows while we are here.
        await refreshTokens.DeleteExpiredAsync(user.Id, now, ct);

        return await session.IssueAsync(user, Guid.CreateVersion7(), ct);
    }
}