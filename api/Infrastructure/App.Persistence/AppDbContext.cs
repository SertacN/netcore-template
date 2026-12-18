using App.Application.Common.Abstractions;
using App.Domain.Emails;
using App.Domain.Notifications;
using App.Domain.Reminders;
using App.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace App.Persistence;

/// EF Core's DbContext is already a unit of work: it collects changes and
/// writes them in one transaction on SaveChangesAsync.
public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<User> Users => Set<User>();
    public DbSet<UserSettings> UserSettings => Set<UserSettings>();
    public DbSet<Address> Addresses => Set<Address>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<ExternalLogin> ExternalLogins => Set<ExternalLogin>();
    public DbSet<UserToken> UserTokens => Set<UserToken>();
    public DbSet<Reminder> Reminders => Set<Reminder>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<ReminderTag> ReminderTags => Set<ReminderTag>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<NotificationDelivery> NotificationDeliveries => Set<NotificationDelivery>();
    public DbSet<PushDevice> PushDevices => Set<PushDevice>();
    public DbSet<EmailTemplate> EmailTemplates => Set<EmailTemplate>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        // Picks up every IEntityTypeConfiguration in this project.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
}