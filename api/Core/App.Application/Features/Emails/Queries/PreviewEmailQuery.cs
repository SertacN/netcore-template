using App.Application.Common.Emails;
using App.Application.Common.Messaging;
using App.Domain.Emails;
using FluentValidation;

namespace App.Application.Features.Emails.Queries;

/// A POST, but a query: it changes nothing. The text travels in the request because it is the
/// text being edited, not a saved one.
public sealed record PreviewEmailQuery(string? TemplateKey, string Subject, string Body) : IRequest<EmailPreviewDto>;

internal sealed class PreviewEmailValidator : AbstractValidator<PreviewEmailQuery>
{
    public PreviewEmailValidator()
    {
        RuleFor(x => x.Subject).MaximumLength(EmailTemplate.SubjectMaxLength);
        RuleFor(x => x.Body).MaximumLength(EmailTemplate.BodyMaxLength);
    }
}

/// Fills the text with each placeholder's example. Placeholder problems do not fail the preview:
/// the editor shows them while the admin is still typing.
internal sealed class PreviewEmailHandler : IRequestHandler<PreviewEmailQuery, EmailPreviewDto>
{
    public Task<EmailPreviewDto> Handle(PreviewEmailQuery request, CancellationToken ct)
    {
        var variables = EmailTemplateRules.VariablesFor(request.TemplateKey);
        var mail = EmailComposer.Build(
            "preview", request.Subject, request.Body, variables.ToDictionary(v => v.Key, v => v.Example));

        return Task.FromResult(new EmailPreviewDto(
            mail.Subject, mail.TextBody, mail.HtmlBody!,
            EmailPlaceholders.Check(request.Subject, request.Body, variables)));
    }
}