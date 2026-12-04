using App.Domain.Common;

namespace App.Domain.Notifications;

/// One message to one user, whatever channels carry it.
public class Notification : BaseEntity
{
    public Guid UserId { get; set; }
    public required string Type { get; set; } // "reminder.due": the client decides what to do by it
    public required string Title { get; set; }
    public string? Body { get; set; }
    public Guid? SourceId { get; set; } // the record it is about (a reminder's id), if any
}