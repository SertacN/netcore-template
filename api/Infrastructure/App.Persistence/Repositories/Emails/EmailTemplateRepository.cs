using App.Application.Features.Emails;
using App.Domain.Emails;
using Microsoft.EntityFrameworkCore;

namespace App.Persistence.Repositories.Emails;

internal sealed class EmailTemplateRepository(AppDbContext db) : Repository<EmailTemplate>(db), IEmailTemplateRepository
{
    public async Task<IReadOnlyList<EmailTemplate>> ListAsync(CancellationToken ct) =>
        await Set.AsNoTracking().ToListAsync(ct);

    public async Task<IReadOnlyList<EmailTemplate>> ListByKeyAsync(string key, CancellationToken ct) =>
        await Set.Where(e => e.Key == key).ToListAsync(ct);

    public Task<EmailTemplate?> GetAsync(string key, string language, CancellationToken ct) =>
        Set.FirstOrDefaultAsync(e => e.Key == key && e.Language == language, ct);
}