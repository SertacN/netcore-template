using App.Domain.Common;

namespace App.Domain.Users;

/// One row per refresh token ever issued. Id = the token's "jti" claim.
/// FamilyId ties together every token of one login session.
public class RefreshToken : BaseEntity
{
    public Guid UserId { get; set; }
    public Guid FamilyId { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? UsedAt { get; set; } // set when it is exchanged for a new pair
    public DateTime? RevokedAt { get; set; } // set on logout or theft detection
}