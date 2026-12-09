using App.Application.Common.Abstractions;
using App.Application.Common.Emails;
using App.Domain.Users;

namespace App.Application.Features.Auth.Emails;

public enum AccountEmail
{
    Verification,
    PasswordReset,
    Reactivation,
    DeletionScheduled,
}

/// Names the user and the kind of mail, never the link: the job creates the token itself,
/// so the secret is never written anywhere (not even into Hangfire's tables).
/// Language: the client's, captured by AccountMailer; null = the default language.
public sealed record AccountEmailPayload(Guid UserId, AccountEmail Kind, string? Language);

public sealed class AccountEmailJob(
    IUserRepository users,
    IUserTokenRepository tokens,
    IUnitOfWork unitOfWork,
    EmailComposer composer,
    IEmailSender email,
    IFrontendLinks links,
    TimeProvider time)
    : IBackgroundJob<AccountEmailPayload>
{
    private static readonly TimeSpan VerificationLifetime = TimeSpan.FromHours(24);
    private static readonly TimeSpan LinkLifetime = TimeSpan.FromHours(1);

    public async Task ExecuteAsync(AccountEmailPayload payload, CancellationToken ct)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var user = await users.GetByIdAsync(payload.UserId, ct);
        if (user is null || user.IsGuest || !StillNeeded(user, payload.Kind, now))
            return;

        // If the mail server fails, Hangfire retries the job: a new token, a new mail.
        // The unsent token is harmless: nobody has it, and it expires.
        var mail = payload.Kind switch
        {
            AccountEmail.Verification => AccountEmails.Verification(user, links.VerifyEmail(
                    await CreateTokenAsync(user, UserTokenPurpose.EmailVerification, now + VerificationLifetime, ct)),
                VerificationLifetime),
            AccountEmail.PasswordReset => AccountEmails.PasswordReset(user, links.ResetPassword(
                    await CreateTokenAsync(user, UserTokenPurpose.PasswordReset, now + LinkLifetime, ct)),
                LinkLifetime),
            AccountEmail.Reactivation => AccountEmails.Reactivation(user, links.ReactivateAccount(
                    await CreateTokenAsync(user, UserTokenPurpose.AccountReactivation, now + LinkLifetime, ct)),
                LinkLifetime),
            AccountEmail.DeletionScheduled => AccountEmails.DeletionScheduled(
                user, user.DeletionRequestedAt!.Value + User.DeletionGracePeriod),
            _ => throw new ArgumentOutOfRangeException(nameof(payload), payload.Kind, null),
        };
        await email.SendAsync(await composer.ComposeAsync(mail, payload.Language, ct), ct);
    }

    // Things may have changed between the request and the job (a Google sign-in confirmed
    // the address, the user signed in and cancelled the deletion...): then no mail.
    private static bool StillNeeded(User user, AccountEmail kind, DateTime now) => kind switch
    {
        AccountEmail.Verification => user.EmailVerifiedAt is null,
        AccountEmail.Reactivation => user.SuspendedUntil > now,
        AccountEmail.DeletionScheduled => user.DeletionRequestedAt is not null,
        _ => true,
    };

    private async Task<string> CreateTokenAsync(User user, UserTokenPurpose purpose, DateTime expiresAt,
        CancellationToken ct)
    {
        var (token, hash) = OneTimeToken.Create();
        tokens.Add(new UserToken { UserId = user.Id, Purpose = purpose, TokenHash = hash, ExpiresAt = expiresAt });
        await unitOfWork.SaveChangesAsync(ct);
        return token;
    }
}