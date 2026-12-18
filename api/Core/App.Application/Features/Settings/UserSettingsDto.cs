using App.Domain.Users;

namespace App.Application.Features.Settings;

/// null TimeZone / Language: not chosen, the client uses the device's own.
public sealed record UserSettingsDto(string? TimeZone, string? Language, bool EmailNotifications)
{
    public static UserSettingsDto From(UserSettings s) =>
        new(s.TimeZone, s.Language, s.EmailNotifications);
}