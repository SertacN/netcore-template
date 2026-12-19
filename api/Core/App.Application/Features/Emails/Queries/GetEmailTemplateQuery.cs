using App.Application.Common.Emails;
using App.Application.Common.Exceptions;
using App.Application.Common.Languages;
using App.Application.Common.Messaging;
using FluentValidation;

namespace App.Application.Features.Emails.Queries;

public sealed record GetEmailTemplateQuery(string Key, string Language) : IRequest<EmailTemplateDto>;

internal sealed class GetEmailTemplateValidator : AbstractValidator<GetEmailTemplateQuery>
{
    public GetEmailTemplateValidator() =>
        RuleFor(x => x.Language).Must(LanguageTags.IsValid);
}

internal sealed class GetEmailTemplateHandler(IEmailTemplateRepository templates)
    : IRequestHandler<GetEmailTemplateQuery, EmailTemplateDto>
{
    public async Task<EmailTemplateDto> Handle(GetEmailTemplateQuery request, CancellationToken ct)
    {
        var language = LanguageTags.Normalize(request.Language);
        var row = await templates.GetAsync(request.Key, language, ct);
        if (row is not null)
            return EmailTemplateDto.From(row);

        // A system template with no text in this language yet: the editor starts from what goes out
        // today (the default language's saved text, or the built-in one). Translating starts here.
        var system = SystemEmailTemplates.Find(request.Key) ?? throw new NotFoundException("email_template_not_found");
        var current = await templates.GetAsync(system.Key, SystemEmailTemplates.DefaultLanguage, ct);
        return new EmailTemplateDto(
            system.Key, language, system.Name, IsSystem: true, IsSaved: false,
            current?.Subject ?? system.DefaultSubject, current?.Body ?? system.DefaultBody, system.Variables);
    }
}