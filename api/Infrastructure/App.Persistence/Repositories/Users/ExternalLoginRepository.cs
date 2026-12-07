using App.Application.Features.Auth;
using App.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace App.Persistence.Repositories.Users;

internal sealed class ExternalLoginRepository(AppDbContext db) : Repository<ExternalLogin>(db), IExternalLoginRepository
{
    public Task<ExternalLogin?> FindAsync(LoginProvider provider, string providerUserId, CancellationToken ct) =>
        Set.FirstOrDefaultAsync(e => e.Provider == provider && e.ProviderUserId == providerUserId, ct);
}