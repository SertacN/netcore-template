using App.Application.Common.Abstractions;
using App.Domain.Notifications;

namespace App.Application.Common.Notifications;

public interface IPushDeviceRepository : IRepository<PushDevice>
{
    Task<PushDevice?> GetByTokenAsync(string provider, string token, CancellationToken ct);
    Task<PushDevice?> GetOwnedAsync(Guid userId, Guid id, CancellationToken ct);
    Task<List<PushDevice>> ListForUserAsync(Guid userId, CancellationToken ct);
    Task<bool> AnyForUserAsync(Guid userId, CancellationToken ct);

    /// Runs immediately: one user's devices now push for another.
    Task ReassignAsync(Guid fromUserId, Guid toUserId, CancellationToken ct);
}