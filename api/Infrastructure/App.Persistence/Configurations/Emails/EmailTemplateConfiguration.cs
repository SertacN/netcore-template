using App.Domain.Emails;
using App.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Persistence.Configurations.Emails;

internal sealed class EmailTemplateConfiguration : IEntityTypeConfiguration<EmailTemplate>
{
    public void Configure(EntityTypeBuilder<EmailTemplate> builder)
    {
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Key).HasMaxLength(EmailTemplate.KeyMaxLength).IsRequired();
        builder.Property(e => e.Language).HasMaxLength(UserSettings.LanguageMaxLength).IsRequired();
        builder.Property(e => e.Name).HasMaxLength(EmailTemplate.NameMaxLength).IsRequired();
        builder.Property(e => e.Subject).HasMaxLength(EmailTemplate.SubjectMaxLength).IsRequired();
        builder.Property(e => e.Body).HasMaxLength(EmailTemplate.BodyMaxLength).IsRequired();

        // One text per template and language; also the index behind "find this key in these languages".
        builder.HasIndex(e => new { e.Key, e.Language }).IsUnique();
    }
}