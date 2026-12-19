using App.Application.Common.Abstractions;
using App.Application.Common.Exceptions;
using App.Application.Common.Languages;
using App.Application.Common.Messaging;
using App.Domain.Emails;
using FluentValidation;

namespace App.Application.Features.Emails.Commands;

/// Language null: every language of the template. On a system template, deleting means "back to
/// the built-in text": the template itself lives in code and cannot go.
public sealed record DeleteEmailTemplateCommand(string Key, string? Language) : IRequest<Unit>;

internal sealed class DeleteEmailTemplateValidator : AbstractValidator<DeleteEmailTemplateCommand>
{
    public DeleteEmailTemplateValidator() =>
        RuleFor(x => x.Language).Must(LanguageTags.IsValid).When(x => x.Language is not null);
}

internal sealed class DeleteEmailTemplateHandler(IEmailTemplateRepository templates, IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteEmailTemplateCommand, Unit>
{
    public async Task<Unit> Handle(DeleteEmailTemplateCommand request, CancellationToken ct)
    {
        IReadOnlyList<EmailTemplate> rows = request.Language is null
            ? await templates.ListByKeyAsync(request.Key, ct)
            : await templates.GetAsync(request.Key, LanguageTags.Normalize(request.Language), ct) is { } found
                ? [found]
                : [];
        if (rows.Count == 0)
            throw new NotFoundException("email_template_not_found");

        foreach (var row in rows)
            templates.Remove(row);
        await unitOfWork.SaveChangesAsync(ct);
        return Unit.Value;
    }
}