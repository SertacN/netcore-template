namespace App.Application.Features.Reminders;

/// A reminder whose time has come, as the dispatcher claimed it. Not an entity:
/// a plain row shape that a raw SQL query fills in (see ReminderRepository.ClaimDueAsync).
public sealed class DueReminder
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Title { get; set; } = "";
    public DateTime RemindAt { get; set; }
}