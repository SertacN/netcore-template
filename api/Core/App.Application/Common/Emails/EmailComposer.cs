using App.Application.Common.Abstractions;

namespace App.Application.Common.Emails;

/// A system mail to send: which template, to whom, with which values.
public sealed record TemplatedEmail(string To, string TemplateKey, IReadOnlyDictionary<string, string> Values);

/// Turns a TemplatedEmail into the mail itself: picks the text, fills it in, adds the HTML part.
public sealed class EmailComposer
{
    public Task<EmailMessage> ComposeAsync(TemplatedEmail email, string? language, CancellationToken ct)
    {
        var template = SystemEmailTemplates.Find(email.TemplateKey)
                       ?? throw new InvalidOperationException($"No system e-mail template '{email.TemplateKey}'.");

        // For now the built-in text. Section 13 first looks for a text saved in the panel, in `language`.
        return Task.FromResult(Build(email.To, template.DefaultSubject, template.DefaultBody, email.Values));
    }

    /// Fills a text and wraps it: also used for mails written in the panel (Section 13).
    public static EmailMessage Build(string to, string subject, string body, IReadOnlyDictionary<string, string> values)
    {
        var text = EmailPlaceholders.Fill(body, values);
        return new EmailMessage(to, EmailPlaceholders.Fill(subject, values), text, EmailLayout.ToHtml(text));
    }
}