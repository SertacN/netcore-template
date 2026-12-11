using App.Application.Common.Abstractions;
using App.Application.Common.Messaging;
using App.Domain.Users;

namespace App.Application.Features.Auth.Lifecycle;

/// Housekeeping: sign-ups nobody confirmed, accounts whose 30 days are over, and mail links
/// that can no longer be used.
public sealed record CleanUpAccountsCommand : IRequest<CleanUpAccountsResult>;

public sealed record CleanUpAccountsResult(int Unverified, int Deleted, int StaleGuests);

internal sealed class CleanUpAccountsHandler(
    IUserRepository users,
    IUserTokenRepository tokens,
    IJobQueue jobs,
    TimeProvider time)
    : IRequestHandler<CleanUpAccountsCommand, CleanUpAccountsResult>
{
    // A week to click the link. After that the address is free again.
    private static readonly TimeSpan UnverifiedLifetime = TimeSpan.FromDays(7);
    private const int DeletionBatch = 200; // the rest waits for the next hour

    public async Task<CleanUpAccountsResult> Handle(CleanUpAccountsCommand request, CancellationToken ct)
    {
        var now = time.GetUtcNow().UtcDateTime;
        await tokens.DeleteExpiredAsync(now, ct);
        var unverified = await users.DeleteUnverifiedAsync(now - UnverifiedLifetime, ct);

        // One user at a time: each delete re-checks its own condition, and a user's files
        // are removed only if their row really went.
        var cutoff = now - User.DeletionGracePeriod;
        var deleted = 0;
        foreach (var userId in await users.ListDeletionDueAsync(cutoff, DeletionBatch, ct))
        {
            if (!await users.DeleteIfDeletionDueAsync(userId, cutoff, ct))
                continue; // signed in a moment ago: the deletion was cancelled

            // The files live outside the database: a retried job removes them.
            jobs.Enqueue<DeleteUserFilesJob, DeleteUserFilesPayload>(new(userId));
            deleted++;
        }

        // Guests nobody has opened the app as for half a year: the same pattern.
        var guestCutoff = now - User.GuestRetention;
        var staleGuests = 0;
        foreach (var guestId in await users.ListStaleGuestsAsync(guestCutoff, DeletionBatch, ct))
        {
            if (!await users.DeleteIfStaleGuestAsync(guestId, guestCutoff, ct))
                continue;
            jobs.Enqueue<DeleteUserFilesJob, DeleteUserFilesPayload>(new(guestId));
            staleGuests++;
        }

        return new CleanUpAccountsResult(unverified, deleted, staleGuests);
    }
}