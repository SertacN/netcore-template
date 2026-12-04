using App.Application.Common.Abstractions;
using App.Domain.Users;

namespace App.Application.Features.Auth;

public interface IUserRepository : IRepository<User>
{
    Task<User?> GetByEmailAsync(string email, CancellationToken ct);
    Task<bool> EmailExistsAsync(string email, CancellationToken ct);

    /// Runs immediately: deletes sign-ups whose address nobody confirmed before the cutoff.
    Task<int> DeleteUnverifiedAsync(DateTime cutoff, CancellationToken ct);

    /// Accounts whose deletion was requested before the cutoff (at most `max` of them).
    Task<IReadOnlyList<Guid>> ListDeletionDueAsync(DateTime cutoff, int max, CancellationToken ct);

    /// Runs immediately. False if the deletion was cancelled (a sign-in) in the meantime.
    Task<bool> DeleteIfDeletionDueAsync(Guid userId, DateTime cutoff, CancellationToken ct);

    /// Runs immediately; never touches a member.
    Task DeleteGuestAsync(Guid guestId, CancellationToken ct);

    /// Guests last seen before the cutoff (at most `max`), and their delete, which checks again.
    Task<IReadOnlyList<Guid>> ListStaleGuestsAsync(DateTime cutoff, int max, CancellationToken ct);

    Task<bool> DeleteIfStaleGuestAsync(Guid guestId, DateTime cutoff, CancellationToken ct);
}