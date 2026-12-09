using App.Domain.Common;

namespace App.Domain.Users;

public class User : BaseEntity
{
    // Field limits: the table (Persistence) and the request rules (Application) both read these,
    // so the two can never drift apart.
    public const int EmailMaxLength = 254; // the longest address the e-mail standards allow
    public const int NameMaxLength = 100; // Name and Surname
    public const int PhoneMaxLength = 16; // "+" and at most 15 digits

    // E.164: a plus sign, then 7 to 15 digits, no spaces or dashes ("+905321234567").
    public const string PhonePattern = @"^\+[1-9]\d{6,14}$";

    // Optional for everyone: a member can sign up with only an e-mail and add a name later.
    public string? Name { get; set; }
    public string? Surname { get; set; }

    // Null only for a guest (IsGuest): the database refuses a member without one.
    public string? Email { get; set; }
    public string? Phone { get; set; } // optional; always E.164 (PhonePattern)
    public string? PasswordHash { get; set; } // null: signed up with Google / Apple and never set one
    public DateTime? EmailVerifiedAt { get; set; } // null: the address is not proven yet, so no sign-in
    public UserRole Role { get; set; } = UserRole.User;

    // How long a deleted account waits before it is erased for good.
    public static readonly TimeSpan DeletionGracePeriod = TimeSpan.FromDays(30);

    // A guest nobody has seen for this long is deleted.
    public static readonly TimeSpan GuestRetention = TimeSpan.FromDays(180);

    // An account without an identity, opened by the app so the user can start at once.
    // Signing in later moves its data into the real account
    public bool IsGuest { get; set; }

    // Updated on sign-in and refresh, at most once a day. Stale guests are judged by it.
    public DateTime? LastSeenAt { get; set; }

    // Paused by the user ("suspend my account"). SuspendedUntil null: until they sign in again;
    // a date: until then, or earlier through a mailed link.
    public DateTime? SuspendedAt { get; set; }
    public DateTime? SuspendedUntil { get; set; }

    // The user asked to delete the account. Any sign-in within DeletionGracePeriod cancels it;
    // after that the row and everything that hangs on it are deleted for real.
    public DateTime? DeletionRequestedAt { get; set; }

    // A dated suspension ends by itself; the other kind ends at the next sign-in.
    public bool IsSuspended(DateTime now) =>
        SuspendedAt is not null && (SuspendedUntil is null || SuspendedUntil > now);

    // Sessions work and notifications go out only for an active account.
    public bool IsActive(DateTime now) => DeletionRequestedAt is null && !IsSuspended(now);
}