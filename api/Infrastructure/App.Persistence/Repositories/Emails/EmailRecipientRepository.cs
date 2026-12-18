using App.Application.Features.Emails;
using App.Domain.Emails;
using Microsoft.EntityFrameworkCore;

namespace App.Persistence.Repositories.Emails;

/// Reads the Users table for the Emails module, which may not use Auth's IUserRepository.
internal sealed class EmailRecipientRepository(AppDbContext db) : IEmailRecipientRepository
{
    public async Task<IReadOnlyList<EmailRecipient>>
        ListAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct) =>
        await db.Users.AsNoTracking()
            .Where(u => userIds.Contains(u.Id) && u.Email != null)
            .Select(u => new EmailRecipient(u.Email!, u.Name, u.Surname))
            .ToListAsync(ct);
}