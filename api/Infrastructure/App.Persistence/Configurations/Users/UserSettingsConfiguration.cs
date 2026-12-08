using App.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Persistence.Configurations.Users;

internal sealed class UserSettingsConfiguration : IEntityTypeConfiguration<UserSettings>
{
    public void Configure(EntityTypeBuilder<UserSettings> builder)
    {
        builder.HasKey(s => s.Id);
        // One-to-one: WithOne (not WithMany) makes EF put a UNIQUE index on UserId,
        // so the database itself refuses a second settings row for the same user.
        builder.HasOne<User>().WithOne().HasForeignKey<UserSettings>(s => s.UserId).OnDelete(DeleteBehavior.Cascade);

        builder.Property(s => s.TimeZone).HasMaxLength(UserSettings.TimeZoneMaxLength);
        builder.Property(s => s.Language)
            .HasMaxLength(UserSettings.LanguageMaxLength); // BCP 47 tags are short; 35 is the common cap
    }
}