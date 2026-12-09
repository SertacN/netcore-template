using App.Application.Common.Abstractions;

namespace App.Application.Features.Auth.Emails;

/// Queues an account mail. The language is captured NOW, from the request: the job runs later,
/// outside any request, and can no longer ask the client.
public sealed class AccountMailer(IJobQueue jobs, IRequestLanguage language)
{
    public void Send(Guid userId, AccountEmail kind) =>
        jobs.Enqueue<AccountEmailJob, AccountEmailPayload>(new(userId, kind, language.Current));
}