namespace App.Application.Common.Emails;

public sealed record EmailText(string Subject, string Body);

/// The texts saved in the panel. Persistence implements it.
public interface IEmailTemplateStore
{
    /// The text of the first of `languages` that has one saved; null when none has.
    Task<EmailText?> FindAsync(string key, IReadOnlyList<string> languages, CancellationToken ct);
}