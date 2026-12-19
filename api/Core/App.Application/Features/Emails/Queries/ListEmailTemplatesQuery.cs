using App.Application.Common.Emails;
using App.Application.Common.Messaging;

namespace App.Application.Features.Emails.Queries;

public sealed record ListEmailTemplatesQuery() : IRequest<IReadOnlyList<EmailTemplateSummaryDto>>;

/// System templates first (always there: they live in code), then the ones written in the panel.
internal sealed class ListEmailTemplatesHandler(IEmailTemplateRepository templates)
    : IRequestHandler<ListEmailTemplatesQuery, IReadOnlyList<EmailTemplateSummaryDto>>
{
    public async Task<IReadOnlyList<EmailTemplateSummaryDto>> Handle(ListEmailTemplatesQuery request,
        CancellationToken ct)
    {
        var rows = (await templates.ListAsync(ct)).ToLookup(e => e.Key);

        var system = SystemEmailTemplates.All.Select(d => new EmailTemplateSummaryDto(
            d.Key, d.Name, IsSystem: true,
            [.. rows[d.Key].Select(e => e.Language).Append(SystemEmailTemplates.DefaultLanguage).Distinct().Order()]));

        var custom = rows
            .Where(g => SystemEmailTemplates.Find(g.Key) is null)
            .Select(g =>
                new EmailTemplateSummaryDto(g.Key, g.First().Name, IsSystem: false,
                    [.. g.Select(e => e.Language).Order()]))
            .OrderBy(t => t.Name, StringComparer.CurrentCultureIgnoreCase);

        return [.. system, .. custom];
    }
}