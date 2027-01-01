using App.Application.Common.Abstractions;
using App.Application.Common.Emails;
using App.Application.Common.Languages;
using App.Application.Common.Messaging;
using App.Domain.Emails;
using FluentValidation;
using Microsoft.Extensions.Caching.Hybrid;

namespace App.Application.Features.Emails.Commands;

/// PUT semantics, like the settings: the editor sends the whole text every time.
/// The first save creates the row: a new key is a new template, a new language a translation.
public sealed record SaveEmailTemplateCommand(string Key, string Language, string? Name, string Subject, string Body)
    : IRequest<EmailTemplateDto>;

internal sealed class SaveEmailTemplateValidator : AbstractValidator<SaveEmailTemplateCommand>
{
    public SaveEmailTemplateValidator()
    {
        RuleFor(x => x.Key).NotEmpty().MaximumLength(EmailTemplate.KeyMaxLength).Matches(EmailTemplate.KeyPattern);
        RuleFor(x => x.Language).Must(LanguageTags.IsValid);
        // A system template's name comes from the code; one written in the panel needs one.
        RuleFor(x => x.Name).NotEmpty().MaximumLength(EmailTemplate.NameMaxLength)
            .When(x => SystemEmailTemplates.Find(x.Key) is null);
        RuleFor(x => x.Subject).NotEmpty().MaximumLength(EmailTemplate.SubjectMaxLength);
        RuleFor(x => x.Body).NotEmpty().MaximumLength(EmailTemplate.BodyMaxLength);
        RuleFor(x => x).Custom((x, context) => EmailTemplateRules.CheckPlaceholders(context, x.Key, x.Subject, x.Body));
    }
}

internal sealed class SaveEmailTemplateHandler(
    IEmailTemplateRepository templates,
    IUnitOfWork unitOfWork,
    HybridCache cache)
    : IRequestHandler<SaveEmailTemplateCommand, EmailTemplateDto>
{
    public async Task<EmailTemplateDto> Handle(SaveEmailTemplateCommand request, CancellationToken ct)
    {
        var language = LanguageTags.Normalize(request.Language);
        var name = SystemEmailTemplates.Find(request.Key)?.Name ?? request.Name!.Trim();

        var row = await templates.GetAsync(request.Key, language, ct);
        if (row is null)
        {
            row = new EmailTemplate { Key = request.Key, Language = language };
            templates.Add(row);
        }

        row.Name = name;
        row.Subject = request.Subject.Trim();
        row.Body = request.Body.Trim();

        // The name belongs to the template, not to one language: every row of the key follows.
        foreach (var other in await templates.ListByKeyAsync(request.Key, ct))
            other.Name = name;

        await unitOfWork.SaveChangesAsync(ct);
        await cache.RemoveByTagAsync(EmailTemplateCache.Tag, ct); // the next mail reads the new text
        return EmailTemplateDto.From(row);
    }
}