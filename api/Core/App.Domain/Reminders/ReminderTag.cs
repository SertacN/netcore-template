namespace App.Domain.Reminders;

/// The join row of the many-to-many relation: "this reminder has this tag".
/// No BaseEntity: the pair (ReminderId, TagId) is the key, so it needs no Id of its own.
public class ReminderTag
{
    public Guid ReminderId { get; set; }
    public Guid TagId { get; set; }
}