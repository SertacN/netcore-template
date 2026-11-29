namespace App.Domain.Common;

/// A row that goes to the trash instead of being deleted: the user can bring it back.
/// After SoftDelete.Retention it is deleted for good, for every entity that implements this.
public interface ISoftDeletable
{
    bool IsDeleted { get; set; }

    // Always UTC. Filled in (and cleared on restore) by Persistence, never by hand.
    DateTime? DeletedAt { get; set; }
}