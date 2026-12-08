using App.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Persistence.Configurations.Users;

internal sealed class AddressConfiguration : IEntityTypeConfiguration<Address>
{
    public void Configure(EntityTypeBuilder<Address> builder)
    {
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Title).HasMaxLength(Address.TitleMaxLength).IsRequired();
        builder.Property(a => a.Line1).HasMaxLength(Address.LineMaxLength).IsRequired();
        builder.Property(a => a.Line2).HasMaxLength(Address.LineMaxLength);
        builder.Property(a => a.Country).HasMaxLength(Address.CountryMaxLength).IsRequired();
        builder.Property(a => a.CountryCode).HasMaxLength(Address.CountryCodeLength).IsFixedLength().IsRequired();
        builder.Property(a => a.City).HasMaxLength(Address.CityMaxLength).IsRequired();
        builder.Property(a => a.District).HasMaxLength(Address.DistrictMaxLength);
        builder.Property(a => a.PostalCode).HasMaxLength(Address.PostalCodeMaxLength);

        // One user, many addresses. When the user deletes their account, the addresses go too.
        builder.HasOne<User>().WithMany().HasForeignKey(a => a.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(a => a.UserId); // "my addresses" is the only query
    }
}