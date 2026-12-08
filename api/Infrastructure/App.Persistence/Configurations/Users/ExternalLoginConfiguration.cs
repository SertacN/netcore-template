using App.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Persistence.Configurations.Users;

internal sealed class ExternalLoginConfiguration : IEntityTypeConfiguration<ExternalLogin>
{
    public void Configure(EntityTypeBuilder<ExternalLogin> builder)
    {
        builder.HasKey(e => e.Id);
        builder.HasOne<User>().WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.Property(e => e.Provider).HasConversion<string>().HasMaxLength(20);
        builder.Property(e => e.ProviderUserId).HasMaxLength(255).IsRequired();
        builder.Property(e => e.Email).HasMaxLength(User.EmailMaxLength);

        // One Google account can belong to one user only; also the index of every external sign-in.
        builder.HasIndex(e => new { e.Provider, e.ProviderUserId }).IsUnique();
        builder.HasIndex(e => e.UserId);
    }
}