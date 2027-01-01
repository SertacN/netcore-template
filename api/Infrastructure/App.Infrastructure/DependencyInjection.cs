using App.Application.Common.Abstractions;
using App.Infrastructure.Auth;
using App.Infrastructure.BackgroundJobs;
using App.Infrastructure.Email;
using App.Infrastructure.Images;
using App.Infrastructure.Links;
using App.Infrastructure.Push;
using App.Infrastructure.Storage;
using Hangfire;
using Hangfire.PostgreSql;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace App.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(o => o.AccessSecret != o.RefreshSecret,
                "Jwt:AccessSecret and Jwt:RefreshSecret must be different.")
            .ValidateOnStart();

        services.AddOptions<StorageOptions>()
            .Bind(configuration.GetSection(StorageOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<EmailOptions>()
            .Bind(configuration.GetSection(EmailOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<FrontendOptions>()
            .Bind(configuration.GetSection(FrontendOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.Configure<ExternalAuthOptions>(configuration.GetSection(ExternalAuthOptions.SectionName));
        services.Configure<PushOptions>(configuration.GetSection(PushOptions.SectionName));

        services.AddSingleton<ITokenService, JwtTokenService>();
        services.AddSingleton<IPasswordHasher, IdentityPasswordHasher>();
        services.AddSingleton<IExternalIdentityVerifier, ExternalIdentityVerifier>();
        services.AddSingleton<IFileStorage, LocalFileStorage>();
        services.AddSingleton<IImageProcessor, SkiaImageProcessor>();
        services.AddSingleton<IEmailSender, SmtpEmailSender>();
        services.AddSingleton<IFrontendLinks, FrontendLinks>();
        AddPush(services, configuration);
        AddCache(services, configuration);

        // Background jobs live in the same PostgreSQL. Hangfire creates its own "hangfire" schema.
        var connectionString = configuration.GetConnectionString("Database");
        services.AddHangfire(config => config
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
            .UseFilter(new AutomaticRetryAttribute { Attempts = 3 })
            .UsePostgreSqlStorage(options => options.UseNpgsqlConnection(connectionString)));
        services.AddHangfireServer(); // the workers run inside the API process
        services.AddScoped<IJobQueue, HangfireJobQueue>();

        return services;
    }

    // HybridCache: a fast copy in this process's memory, a shared one in Redis. Redis keeps entries
    // across restarts and lets every API instance see them. No Redis configured (development without
    // it, tests): memory only, everything else works the same.
    private static void AddCache(IServiceCollection services, IConfiguration configuration)
    {
        var redis = configuration.GetConnectionString("Redis");
        if (!string.IsNullOrWhiteSpace(redis))
            services.AddStackExchangeRedisCache(o => o.Configuration = redis);

        services.AddHybridCache(o => o.DefaultEntryOptions = new HybridCacheEntryOptions
        {
            Expiration = TimeSpan.FromHours(1), // Redis
            LocalCacheExpiration = TimeSpan.FromMinutes(5), // this process
        });
    }

    // Only the configured push services are registered. PushGateway receives all of them.
    private static void AddPush(IServiceCollection services, IConfiguration configuration)
    {
        var push = configuration.GetSection(PushOptions.SectionName).Get<PushOptions>() ?? new PushOptions();

        if (push.EnableLogProvider)
            services.AddSingleton<IPushProvider, LogPushProvider>();
        if (!string.IsNullOrWhiteSpace(push.FcmServiceAccountFile))
            services.AddSingleton<IPushProvider, FcmPushProvider>();
        if (push.ExpoEnabled)
            services.AddHttpClient<IPushProvider, ExpoPushProvider>(client =>
            {
                if (!string.IsNullOrWhiteSpace(push.ExpoAccessToken))
                    client.DefaultRequestHeaders.Authorization = new("Bearer", push.ExpoAccessToken);
            });

        // Scoped, not singleton: the Expo provider holds an HttpClient from the factory,
        // which must not live forever (DNS changes would never be seen).
        services.AddScoped<IPushGateway, PushGateway>();
    }
}