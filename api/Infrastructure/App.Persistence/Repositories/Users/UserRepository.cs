using App.Application.Features.Auth;
using App.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace App.Persistence.Repositories.Users;

internal sealed class UserRepository(AppDbContext db) : Repository<User>(db), IUserRepository
{
    public Task<User?> GetByEmailAsync(string email, CancellationToken ct) =>
        Set.FirstOrDefaultAsync(u => u.Email == email, ct);

    public Task<bool> EmailExistsAsync(string email, CancellationToken ct) =>
        Set.AnyAsync(u => u.Email == email, ct);

    // UpdatedAt, not CreatedAt: signing up again with the same address restarts the clock.
    // The database's cascade removes their tokens too.
    // A guest has no address to confirm either: "!IsGuest" keeps them out of this cleanup.
    public Task<int> DeleteUnverifiedAsync(DateTime cutoff, CancellationToken ct) =>
        Set.Where(u => u.EmailVerifiedAt == null && !u.IsGuest && u.UpdatedAt < cutoff).ExecuteDeleteAsync(ct);

    public async Task<IReadOnlyList<Guid>> ListDeletionDueAsync(DateTime cutoff, int max, CancellationToken ct) =>
        await Set.Where(u => u.DeletionRequestedAt < cutoff)
            .OrderBy(u => u.DeletionRequestedAt)
            .Select(u => u.Id)
            .Take(max).ToListAsync(ct);

    // The condition is checked again INSIDE the DELETE: a sign-in a moment ago wins.
    // The database's cascades remove every row that hangs on the user.
    public async Task<bool> DeleteIfDeletionDueAsync(Guid userId, DateTime cutoff, CancellationToken ct) =>
        await Set.Where(u => u.Id == userId && u.DeletionRequestedAt < cutoff).ExecuteDeleteAsync(ct) == 1;

    public Task DeleteGuestAsync(Guid guestId, CancellationToken ct) =>
        Set.Where(u => u.Id == guestId && u.IsGuest).ExecuteDeleteAsync(ct);

    public async Task<IReadOnlyList<Guid>> ListStaleGuestsAsync(DateTime cutoff, int max, CancellationToken ct) =>
        await Set.Where(u => u.IsGuest && u.LastSeenAt < cutoff)
            .OrderBy(u => u.LastSeenAt)
            .Select(u => u.Id)
            .Take(max).ToListAsync(ct);

    public async Task<bool> DeleteIfStaleGuestAsync(Guid guestId, DateTime cutoff, CancellationToken ct) =>
        await Set.Where(u => u.Id == guestId && u.IsGuest && u.LastSeenAt < cutoff).ExecuteDeleteAsync(ct) == 1;
}