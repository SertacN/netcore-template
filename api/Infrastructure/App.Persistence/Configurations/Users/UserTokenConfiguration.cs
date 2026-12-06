using App.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Persistence.Configurations.Users;

internal sealed class UserTokenConfiguration : IEntityTypeConfiguration<UserToken>
{
    public void Configure(EntityTypeBuilder<UserToken> builder)
    {
        builder.HasKey(u => u.Id);
        builder.HasOne<User>().WithMany().HasForeignKey(u => u.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.Property(u => u.Purpose).HasConversion<string>().HasMaxLength(30);
        builder.Property(u => u.TokenHash).HasMaxLength(64).IsFixedLength().IsRequired(); // SHA-256 as hex

        builder.HasIndex(u => u.TokenHash).IsUnique(); // a clicked link is looked up by its hash
        builder.HasIndex(u => u.UserId);
    }
}