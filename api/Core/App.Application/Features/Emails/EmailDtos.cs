using App.Application.Common.Emails;
using App.Domain.Emails;

namespace App.Application.Features.Emails;

/// A row of the template list: one per key, with the languages it has a text in.
/// A system template always lists the default language: its built-in text counts.
public sealed record EmailTemplateSummaryDto(string Key, string Name, bool IsSystem, IReadOnlyList<string> Languages);

/// One template in one language, for the editor, with the placeholders it may use.
/// IsSaved false: this language has no text of its own yet; Subject and Body show what goes out now.
public sealed record EmailTemplateDto(
    string Key,
    string Language,
    string Name,
    bool IsSystem,
    bool IsSaved,
    string Subject,
    string Body,
    IReadOnlyList<EmailVariable> Variables)
{
    public static EmailTemplateDto From(EmailTemplate row) =>
        new(row.Key, row.Language, row.Name, SystemEmailTemplates.Find(row.Key) is not null, IsSaved: true, row.Subject,
            row.Body, EmailTemplateRules.VariablesFor(row.Key));
}

/// Problems: the placeholder problems of the text, shown under the editor while typing.
public sealed record EmailPreviewDto(string Subject, string TextBody, string HtmlBody, IReadOnlyList<string> Problems);

public sealed record SendEmailResult(int Queued);