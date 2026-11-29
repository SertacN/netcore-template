namespace App.Domain.Common;

public abstract class BaseEntity
{
    // Version 7 GUIDs are time-ordered: unguessable like a random GUID,
    // but they keep the primary-key index tidy like an auto-increment.
    public Guid Id { get; set; } = Guid.CreateVersion7();

    // Always UTC. Filled in by Persistence when the row is saved, never by hand.
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}