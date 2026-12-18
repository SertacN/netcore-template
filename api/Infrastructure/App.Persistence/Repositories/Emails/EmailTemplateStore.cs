using App.Application.Common.Emails;
using Microsoft.EntityFrameworkCore;

namespace App.Persistence.Repositories.Emails;

internal sealed class EmailTemplateStore(AppDbContext db) : IEmailTemplateStore
{
    public async Task<EmailText?> FindAsync(string key, IReadOnlyList<string> languages, CancellationToken ct)
    {
        // One query for every candidate language; then the ORDER of `languages` decides, not the database.
        var rows = await db.EmailTemplates.AsNoTracking()
            .Where(t => t.Key == key && languages.Contains(t.Language))
            .Select(t => new { t.Language, t.Subject, t.Body })
            .ToListAsync(ct);

        foreach (var language in languages)
            if (rows.FirstOrDefault(r => r.Language == language) is { } row)
                return new EmailText(row.Subject, row.Body);
        return null;
    }
}