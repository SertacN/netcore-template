using App.Domain.Common;

namespace App.Domain.Reminders;

public class Reminder : BaseEntity, ISoftDeletable, IHasFiles
{
    public const int TitleMaxLength = 200;
    public const int NoteMaxLength = 2000;
    public const int ImageUrlMaxLength = 500;

    public Guid UserId { get; set; } // the owner: every query filters on it
    public required string Title { get; set; }
    public string? Note { get; set; }
    public DateTime RemindAt { get; set; } // always UTC; shown in the user's time zone (UserSettings)
    public ReminderStatus Status { get; set; } = ReminderStatus.Pending;
    public string? ImageUrl { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }

    // Written as "IHasFiles.FileUrls": only the trash cleanup sees it, and EF Core does not
    // take it for a column.
    IEnumerable<string?> IHasFiles.FileUrls => [ImageUrl];
}