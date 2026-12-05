using App.Application.Common.Abstractions;
using App.Domain.Users;

namespace App.Application.Features.Settings;

public interface IUserSettingsRepository : IRepository<UserSettings>
{
    Task<UserSettings?> GetByUserIdAsync(Guid userId, CancellationToken ct);

    /// Runs immediately. Gives one user's settings to another, unless that one has their own.
    Task ReassignIfMissingAsync(Guid fromUserId, Guid toUserId, CancellationToken ct);
}