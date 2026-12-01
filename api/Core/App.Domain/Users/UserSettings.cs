using App.Domain.Common;

namespace App.Domain.Users;

/// A user's preferences: at most one row per user (one-to-one).
/// null = "not chosen": the client falls back to the device's own time zone and language.
public class UserSettings : BaseEntity
{
    public Guid UserId { get; set; } // unique: one settings row per user
    public string? TimeZone { get; set; } // IANA id ("Europe/Istanbul")
    public string? Language { get; set; } // BCP 47 tag ("en", "en-GB")
    public bool EmailNotifications { get; set; } // opt-in: off until the user turns it on
}