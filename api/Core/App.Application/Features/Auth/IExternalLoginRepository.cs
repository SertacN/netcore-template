using App.Application.Common.Abstractions;
using App.Domain.Users;

namespace App.Application.Features.Auth;

public interface IExternalLoginRepository : IRepository<ExternalLogin>
{
    Task<ExternalLogin?> FindAsync(LoginProvider provider, string providerUserId, CancellationToken ct);
}