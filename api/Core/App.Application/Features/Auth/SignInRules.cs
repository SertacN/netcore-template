using App.Application.Common.Abstractions;
using App.Application.Common.Exceptions;
using App.Application.Features.Auth.Emails;
using App.Domain.Users;

namespace App.Application.Features.Auth;

/// Every way in (password, mailed link, Google / Apple) passes through here, AFTER the
/// user has proven who they are.
internal static class SignInRules
{
    public static void Admit(User user, DateTime now, AccountMailer mail)
    {
        // A dated suspension blocks the sign-in until its date. The owner (they just proved
        // it) gets a link that ends it early: the mail is the second "yes, I mean it".
        if (user.SuspendedUntil > now)
        {
            mail.Send(user.Id, AccountEmail.Reactivation);
            throw new ForbiddenException("account_suspended");
        }

        // Saved together with the new session.
        user.SuspendedAt = null; // any other suspension ends with the sign-in
        user.SuspendedUntil = null;
        user.DeletionRequestedAt = null; // signing in within the 30 days cancels the deletion
    }
}