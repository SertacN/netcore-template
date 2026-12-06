using App.Domain.Reminders;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Persistence.Configurations.Reminders;

/// The many-to-many join table: two one-to-many relations side by side.
internal sealed class ReminderTagConfiguration : IEntityTypeConfiguration<ReminderTag>
{
    public void Configure(EntityTypeBuilder<ReminderTag> builder)
    {
        // Composite key: the same tag cannot be put on the same reminder twice.
        builder.HasKey(r => new { r.ReminderId, r.TagId });

        builder.HasOne<Reminder>().WithMany().HasForeignKey(r => r.ReminderId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Tag>().WithMany().HasForeignKey(r => r.TagId).OnDelete(DeleteBehavior.Cascade);

        // The key already starts with ReminderId; this one serves "every reminder with this tag".
        builder.HasIndex(r => r.TagId);
    }
}