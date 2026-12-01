using App.Domain.Common;

namespace App.Domain.Users;

/// A single-use secret we mailed to the user, as a link (verify the address, reset the password).
/// Only its SHA-256 hash is stored: a leaked database holds no working link.
public class UserToken : BaseEntity
{
    public Guid UserId { get; set; }
    public UserTokenPurpose Purpose { get; set; }
    public required string TokenHash { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? UsedAt { get; set; } // set when the link is used: it never works twice
}