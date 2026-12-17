using App.Domain.Common;
using App.Domain.Reminders;

namespace App.Application.Features.Reminders;

/// DeletedAt / PurgeAt are filled only in the trash: when it was deleted, and when it goes for good.
public sealed record ReminderDto(
    Guid Id,
    string Title,
    string? Note,
    DateTime RemindAt,
    ReminderStatus Status,
    string? ImageUrl,
    IReadOnlyList<string> Tags,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    DateTime? DeletedAt,
    DateTime? PurgeAt)
{
    public static ReminderDto From(Reminder r, IReadOnlyList<string> tags) =>
        new(r.Id, r.Title, r.Note, r.RemindAt, r.Status, r.ImageUrl, tags, r.CreatedAt, r.UpdatedAt,
            r.DeletedAt, r.DeletedAt + SoftDelete.Retention);
}