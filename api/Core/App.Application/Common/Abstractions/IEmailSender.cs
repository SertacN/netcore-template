namespace App.Application.Common.Abstractions;

public sealed record EmailMessage(string To, string Subject, string TextBody);

/// Sends one e-mail now. Throws when the mail server refuses: callers run in retried jobs.
public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken ct);
}