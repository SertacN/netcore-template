namespace App.Application.Common.Abstractions;

/// HtmlBody is optional: without it the mail goes out as plain text only.
public sealed record EmailMessage(string To, string Subject, string TextBody, string? HtmlBody = null);

/// Sends one e-mail now. Throws when the mail server refuses: callers run in retried jobs.
public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken ct);
}