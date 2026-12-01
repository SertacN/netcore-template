using App.Domain.Common;

namespace App.Domain.Users;

/// "This Google / Apple account belongs to this user." A user can link several (one-to-many).
public class ExternalLogin : BaseEntity
{
    public Guid UserId { get; set; }
    public LoginProvider Provider { get; set; }
    public required string ProviderUserId { get; set; }
    public string? Email { get; set; } // what the provider said when linking; informational
}