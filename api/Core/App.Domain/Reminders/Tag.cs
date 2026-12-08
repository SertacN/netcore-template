using App.Domain.Common;

namespace App.Domain.Reminders;

/// A label such as "work" or "health". Every user has their own set.
public class Tag : BaseEntity
{
    public const int NameMaxLength = 50;

    public Guid UserId { get; set; }
    public required string Name { get; set; } // normalized: trimmed, lower case
}