using System.Reflection;
using System.Text.Json;
using App.Application.Common.Abstractions;
using App.Application.Common.Behaviors;
using App.Application.Common.Emails;
using App.Application.Common.Guests;
using App.Application.Common.Messaging;
using App.Application.Common.Notifications;
using App.Application.Features.Auth;
using App.Application.Features.Auth.Emails;
using App.Application.Features.Auth.Guests;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace App.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = typeof(DependencyInjection).Assembly;

        // The clock, as a service: tests can replace it with a fake one.
        services.TryAddSingleton(TimeProvider.System);

        services.AddScoped<ISender, Sender>();
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        services.AddValidatorsFromAssembly(assembly, includeInternalTypes: true);

        // Error keys follow the JSON field names: "title", not "Title".
        ValidatorOptions.Global.PropertyNameResolver = (_, member, _) =>
            member is null ? null! : JsonNamingPolicy.CamelCase.ConvertName(member.Name);

        // Messages are for developers and the same on every machine: English, whatever the OS language.
        // (The client shows its own text by "code" and the keys of "errors".)
        ValidatorOptions.Global.LanguageManager.Enabled = false;

        // "'remindAt' must not be empty.", not "'remind At'".
        ValidatorOptions.Global.DisplayNameResolver = (_, member, _) =>
            member is null ? null! : JsonNamingPolicy.CamelCase.ConvertName(member.Name);

        RegisterImplementations(services, assembly, typeof(IRequestHandler<,>), asSelf: false);
        RegisterImplementations(services, assembly, typeof(IBackgroundJob<>), asSelf: true);

        // Feature-specific services are added here.
        services.AddScoped<SessionIssuer>();
        services.AddScoped<INotifier, Notifier>();
        services.AddScoped<EmailComposer>();
        services.AddScoped<AccountMailer>();
        services.AddScoped<GuestAdoption>();

        // Every module's IGuestMerger, found like the handlers: a new module's is picked up by itself.
        RegisterImplementations(services, assembly, typeof(IGuestMerger), asSelf: false);

        return services;
    }

    // Finds every class that implements the open generic interface and registers it.
    // A new handler is picked up the moment it exists: nothing to add by hand.
    private static void RegisterImplementations(IServiceCollection services, Assembly assembly, Type openInterface,
        bool asSelf)
    {
        foreach (var type in assembly.GetTypes().Where(t => t is { IsClass: true, IsAbstract: false }))
        {
            foreach (var service in type.GetInterfaces()
                         .Where(i => i == openInterface
                                     || (i.IsGenericType && i.GetGenericTypeDefinition() == openInterface)))
            {
                if (asSelf) services.TryAddScoped(type);
                else services.AddScoped(service, type);
            }
        }
    }
}