using App.Domain.Common;

namespace App.Domain.Notifications;

/// A device that can receive push messages. Provider names the service the token belongs to
/// ("fcm", "apns", "expo"...). Which services exist is not the domain's business.
public class PushDevice : BaseEntity
{
    public const int ProviderMaxLength = 20;
    public const int TokenMaxLength = 512;

    public Guid UserId { get; set; }
    public required string Provider { get; set; }
    public required string Token { get; set; }
}