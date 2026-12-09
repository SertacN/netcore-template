namespace App.Application.Common.Emails;

/// The mails the system sends by itself. The built-in text is used until someone saves
/// their own in the panel (Section 13). A new system mail: add it here and to All.
public static class SystemEmailTemplates
{
    /// The language the built-in texts are written in, and the last fallback of every mail.
    public const string DefaultLanguage = "en";

    private static readonly EmailVariable Name = new("name", Required: false, Example: "Ada");

    public static readonly EmailTemplateDefinition AccountVerification = new(
        "account.verification",
        "Account: confirm e-mail address",
        [Name, new("link", true, "https://example.com/verify-email?token=..."), new("expiresInHours", false, "24")],
        "Confirm your e-mail address",
        """
        Hello {{name}},

        Open this link to confirm your address. It works once, for {{expiresInHours}} hours:
        {{link}}

        If you did not sign up, ignore this mail: without the confirmation nobody can use the account.
        """);

    public static readonly EmailTemplateDefinition PasswordReset = new(
        "account.password-reset",
        "Account: reset password",
        [Name, new("link", true, "https://example.com/reset-password?token=..."), new("expiresInMinutes", false, "60")],
        "Reset your password",
        """
        Hello {{name}},

        Open this link to choose a new password. It works once, for {{expiresInMinutes}} minutes:
        {{link}}

        If you did not ask for this, ignore this mail: your password stays as it is.
        """);

    public static readonly EmailTemplateDefinition Reactivation = new(
        "account.reactivation",
        "Account: end a suspension",
        [
            Name, new("link", true, "https://example.com/reactivate-account?token=..."),
            new("suspendedUntil", false, "2026-12-31 09:00"), new("expiresInMinutes", false, "60")
        ],
        "Reactivate your account",
        """
        Hello {{name}},

        Your account is suspended until {{suspendedUntil}} (UTC).
        To end the suspension now, open this link. It works once, for {{expiresInMinutes}} minutes:
        {{link}}

        If it was not you who tried to sign in, change your password.
        """);

    public static readonly EmailTemplateDefinition DeletionScheduled = new(
        "account.deletion-scheduled",
        "Account: deletion scheduled",
        [Name, new("deleteAt", false, "2026-12-31")],
        "Your account will be deleted",
        """
        Hello {{name}},

        Your account and all of its data will be deleted for good on {{deleteAt}} (UTC).
        Changed your mind? Just sign in before then and nothing will be deleted.

        If you did not ask for this, sign in now and change your password.
        """);

    public static IReadOnlyList<EmailTemplateDefinition> All { get; } =
        [AccountVerification, PasswordReset, Reactivation, DeletionScheduled];

    /// What a template written in the panel may use: the recipient's own details.
    public static IReadOnlyList<EmailVariable> RecipientVariables { get; } =
        [Name, new("surname", false, "Lovelace"), new("email", false, "ada@example.com")];

    public static EmailTemplateDefinition? Find(string key) => All.FirstOrDefault(t => t.Key == key);
}