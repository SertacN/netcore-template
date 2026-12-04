using App.Domain.Common;

namespace App.Domain.Notifications;

/// One channel's attempt to carry one notification. The e-mail can succeed while
/// the push fails: each delivery keeps its own result.
public class NotificationDelivery : BaseEntity
{
    public Guid NotificationId { get; set; }
    public NotificationChannel Channel { get; set; }
    public DeliveryStatus Status { get; set; } = DeliveryStatus.Pending;
    public int Attempts { get; set; }
    public string? LastError { get; set; }
    public DateTime? SentAt { get; set; }
}