using App.Domain.Reminders;
using App.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Persistence.Configurations.Reminders;

internal sealed class ReminderConfiguration : IEntityTypeConfiguration<Reminder>
{
    public void Configure(EntityTypeBuilder<Reminder> builder)
    {
        builder.HasKey(r => r.Id);
        builder.HasOne<User>().WithMany().HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.Property(r => r.Title).HasMaxLength(Reminder.TitleMaxLength).IsRequired();
        builder.Property(r => r.Note).HasMaxLength(Reminder.NoteMaxLength);
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(r => r.ImageUrl).HasMaxLength(Reminder.ImageUrlMaxLength);

        // Every list query filters by owner and sorts by time.
        builder.HasIndex(r => new { r.UserId, r.RemindAt });

        // The dispatcher's query, every 30 seconds. A PARTIAL index: only rows still waiting
        // are in it, so it stays tiny no matter how many sent/done reminders pile up.
        builder.HasIndex(r => r.RemindAt)
            .HasFilter("\"Status\" = 'Pending' AND NOT \"IsDeleted\"")
            .HasDatabaseName("IX_Reminders_Due");

        // Soft delete: every LINQ query on Reminders silently skips deleted rows.
        builder.HasQueryFilter(QueryFilters.SoftDelete, r => !r.IsDeleted);
    }
}