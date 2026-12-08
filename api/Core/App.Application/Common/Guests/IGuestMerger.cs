namespace App.Application.Common.Guests;

/// A module's answer to "a guest signed in to an account: what happens to the guest's rows?"
/// Runs before the guest row is deleted; whatever no merger moves goes with it (cascade).
/// Must be safe to run twice: a sign-in that failed halfway is simply tried again.
public interface IGuestMerger
{
    Task MergeAsync(Guid guestId, Guid userId, CancellationToken ct);
}