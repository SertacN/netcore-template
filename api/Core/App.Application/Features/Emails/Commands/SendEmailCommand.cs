using App.Application.Common.Abstractions;
using App.Application.Common.Emails;
using App.Application.Common.Messaging;
using App.Application.Features.Emails.Jobs;
using App.Domain.Emails;
using App.Domain.Users;
using FluentValidation;

namespace App.Application.Features.Emails.Commands;

/// A simple send: the admin picks a template in the panel, may change the text for this one
/// mail, and sends it to a few users or addresses. The FINAL text comes in, not a template id:
/// editing the template later never changes what was sent.
public sealed record SendEmailCommand(
    IReadOnlyList<Guid> UserIds,
    IReadOnlyList<string> Addresses,
    string Subject,
    string Body) : IRequest<SendEmailResult>;

internal sealed class SendEmailValidator : AbstractValidator<SendEmailCommand>
{
    public SendEmailValidator()
    {
        RuleFor(x => x.UserIds.Count + x.Addresses.Count)
            .InclusiveBetween(1, EmailTemplateRules.MaxRecipients).OverridePropertyName("Recipients");
        RuleForEach(x => x.Addresses).NotEmpty().EmailAddress().MaximumLength(User.EmailMaxLength);
        RuleFor(x => x.Subject).NotEmpty().MaximumLength(EmailTemplate.SubjectMaxLength);
        RuleFor(x => x.Body).NotEmpty().MaximumLength(EmailTemplate.BodyMaxLength);
        // A panel mail may use the recipient's details only.
        RuleFor(x => x).Custom((x, context) => EmailTemplateRules.CheckPlaceholders(context, null, x.Subject, x.Body));
    }
}

internal sealed class SendEmailHandler(IEmailRecipientRepository recipients, IJobQueue jobs)
    : IRequestHandler<SendEmailCommand, SendEmailResult>
{
    public async Task<SendEmailResult> Handle(SendEmailCommand request, CancellationToken ct)
    {
        // A bare address has no account behind it: only {{email}} is known.
        var members = await recipients.ListAsync(request.UserIds, ct);
        var everyone = members
            .Concat(request.Addresses.Select(a => new EmailRecipient(a.Trim(), null, null)))
            .DistinctBy(r => r.Email.ToLowerInvariant())
            .ToList();

        // Each mail is filled in for its own recipient: everyone gets their own name, never a list of others.
        foreach (var r in everyone)
        {
            var values = new Dictionary<string, string>
            {
                ["name"] = EmailPlaceholders.NameOrMailbox(r.Name, r.Email), ["surname"] = r.Surname ?? "",
                ["email"] = r.Email
            };
            jobs.Enqueue<SendEmailJob, EmailMessage>(
                EmailComposer.Build(r.Email, request.Subject, request.Body, values));
        }

        return new SendEmailResult(everyone.Count);
    }
}