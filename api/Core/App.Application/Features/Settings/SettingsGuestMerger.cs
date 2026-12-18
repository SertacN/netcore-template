using App.Application.Common.Guests;

namespace App.Application.Features.Settings;

/// The account's own settings win. The guest's are kept only if the account never saved any.
internal sealed class SettingsGuestMerger(IUserSettingsRepository settings) : IGuestMerger
{
    public Task MergeAsync(Guid guestId, Guid userId, CancellationToken ct) =>
        settings.ReassignIfMissingAsync(guestId, userId, ct);
}