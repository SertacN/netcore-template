using App.Domain.Notifications;
using App.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Persistence.Configurations.Notifications;

internal sealed class PushDeviceConfiguration : IEntityTypeConfiguration<PushDevice>
{
    public void Configure(EntityTypeBuilder<PushDevice> builder)
    {
        builder.HasKey(p => p.Id);
        builder.HasOne<User>().WithMany().HasForeignKey(p => p.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.Property(p => p.Provider).HasMaxLength(PushDevice.ProviderMaxLength).IsRequired();
        builder.Property(p => p.Token).HasMaxLength(PushDevice.TokenMaxLength).IsRequired();

        // A device token is one device: it can belong to one user at a time.
        builder.HasIndex(p => new { p.Provider, p.Token }).IsUnique();
        builder.HasIndex(p => p.UserId);
    }
}