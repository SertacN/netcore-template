using App.Application.Common.Abstractions;
using App.Domain.Emails;

namespace App.Application.Features.Emails;

public interface IEmailTemplateRepository : IRepository<EmailTemplate>
{
    /// Every row: the table holds a handful of templates times a handful of languages.
    Task<IReadOnlyList<EmailTemplate>> ListAsync(CancellationToken ct);

    /// Every language of one template, tracked: a save renames them all.
    Task<IReadOnlyList<EmailTemplate>> ListByKeyAsync(string key, CancellationToken ct);

    Task<EmailTemplate?> GetAsync(string key, string language, CancellationToken ct);
}