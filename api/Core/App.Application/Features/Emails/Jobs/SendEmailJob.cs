using App.Application.Common.Abstractions;

namespace App.Application.Features.Emails.Jobs;

/// One mail per job: when a server refuses one address, only that one is tried again.
public sealed class SendEmailJob(IEmailSender email) : IBackgroundJob<EmailMessage>
{
    public Task ExecuteAsync(EmailMessage payload, CancellationToken ct) => email.SendAsync(payload, ct);
}