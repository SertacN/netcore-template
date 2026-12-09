using System.Globalization;
using App.Application.Common.Emails;
using App.Domain.Users;

namespace App.Application.Features.Auth.Emails;

/// Which template each account mail uses, and the values it fills in. No text here: the texts
/// are templates (SystemEmailTemplates, and the panel once the Emails module exists).
internal static class AccountEmails
{
    // Only members get account mail; a guest has no address (AccountEmailJob skips them).
    private static string To(User user) =>
        user.Email ?? throw new InvalidOperationException("A guest has no address to mail.");

    private static Dictionary<string, string> Values(User user, params (string Key, string Value)[] more)
    {
        var values = new Dictionary<string, string> { ["name"] = EmailPlaceholders.NameOrMailbox(user.Name, To(user)) };
        foreach (var (key, value) in more)
            values[key] = value;
        return values;
    }

    // Dates and numbers are written the same way in every language: the template decides the words.
    private static string Number(double value) => ((int)value).ToString(CultureInfo.InvariantCulture);

    public static TemplatedEmail Verification(User user, string link, TimeSpan lifetime) => new(
        To(user), SystemEmailTemplates.AccountVerification.Key,
        Values(user, ("link", link), ("expiresInHours", Number(lifetime.TotalHours))));

    public static TemplatedEmail PasswordReset(User user, string link, TimeSpan lifetime) => new(
        To(user), SystemEmailTemplates.PasswordReset.Key,
        Values(user, ("link", link), ("expiresInMinutes", Number(lifetime.TotalMinutes))));

    public static TemplatedEmail Reactivation(User user, string link, TimeSpan lifetime) => new(
        To(user), SystemEmailTemplates.Reactivation.Key,
        Values(user, ("link", link), ("expiresInMinutes", Number(lifetime.TotalMinutes)),
            ("suspendedUntil", user.SuspendedUntil?.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) ?? "")));

    public static TemplatedEmail DeletionScheduled(User user, DateTime deleteAt) => new(
        To(user), SystemEmailTemplates.DeletionScheduled.Key,
        Values(user, ("deleteAt", deleteAt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))));
}