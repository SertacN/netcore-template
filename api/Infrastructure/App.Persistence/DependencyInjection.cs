using App.Application.Common.Abstractions;
using App.Application.Common.Emails;
using App.Application.Common.Notifications;
using App.Application.Features.Auth;
using App.Application.Features.Emails;
using App.Application.Features.Reminders;
using App.Application.Features.Settings;
using App.Persistence.Interceptors;
using App.Persistence.Repositories;
using App.Persistence.Repositories.Emails;
using App.Persistence.Repositories.Notifications;
using App.Persistence.Repositories.Reminders;
using App.Persistence.Repositories.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace App.Persistence;

public static class DependencyInjection
{
    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Database");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("ConnectionStrings:Database is not configured.");

        services.AddSingleton<TimestampsInterceptor>();
        services.AddDbContext<AppDbContext>((sp, options) => options
            .UseNpgsql(connectionString)
            .AddInterceptors(sp.GetRequiredService<TimestampsInterceptor>()));

        // The same AppDbContext instance answers as the unit of work.
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>());

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IUserTokenRepository, UserTokenRepository>();
        services.AddScoped<IExternalLoginRepository, ExternalLoginRepository>();
        services.AddScoped<IReminderRepository, ReminderRepository>();
        services.AddScoped<ITrashPurger, TrashPurger>();
        services.AddScoped<ITagRepository, TagRepository>();
        services.AddScoped<IUserSettingsRepository, UserSettingsRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<IPushDeviceRepository, PushDeviceRepository>();
        services.AddScoped<IEmailTemplateRepository, EmailTemplateRepository>();
        services.AddScoped<IEmailRecipientRepository, EmailRecipientRepository>();
        services.AddScoped<IEmailTemplateStore, EmailTemplateStore>();

        return services;
    }
}