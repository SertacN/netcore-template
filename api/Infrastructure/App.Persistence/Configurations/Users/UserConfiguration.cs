using App.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Persistence.Configurations.Users;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.HasKey(u => u.Id);
        builder.Property(u => u.Name).HasMaxLength(User.NameMaxLength);
        builder.Property(u => u.Surname).HasMaxLength(User.NameMaxLength);
        builder.Property(u => u.Email).HasMaxLength(User.EmailMaxLength);
        builder.HasIndex(u => u.Email).IsUnique(); // PostgreSQL lets any number of NULLs (guests) through

        // A guest has no address and a member always has one: the database itself refuses anything else.
        // Name and Surname are optional for everyone, so they are not in here.
        builder.ToTable(t => t.HasCheckConstraint("CK_Users_GuestOrIdentity",
            "(\"IsGuest\" AND \"Email\" IS NULL) OR " +
            "(NOT \"IsGuest\" AND \"Email\" IS NOT NULL)"));

        // Behind "guests nobody has seen for 180 days": a partial index, members are not in it.
        builder.HasIndex(u => u.LastSeenAt).HasFilter("\"IsGuest\"");
        builder.Property(u => u.Phone).HasMaxLength(User.PhoneMaxLength); // "+" and at most 15 digits (E.164)

        // Stored as text ("Admin"), not a number: readable in the database, safe to reorder.
        builder.Property(u => u.Role).HasConversion<string>().HasMaxLength(20);
    }
}