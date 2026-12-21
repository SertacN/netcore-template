using System.Text;
using App.Application.Common.Exceptions;
using App.Application.Common.Messaging;
using App.Application.Features.Auth.Registration;
using App.Domain.Users;
using App.Persistence;
using Microsoft.EntityFrameworkCore;

namespace App.API.Cli;

/// One-off admin tasks, run with the API's own configuration and DI, then exit:
///   dotnet App.API.dll migrate
///   dotnet App.API.dll create-user <email> <name> <surname> [admin|user]
/// The password is asked for, never an argument: arguments stay in the shell history
/// and show up in the server's process list.
public static class CliCommands
{
    private const string CreateUserUsage = "usage: create-user <email> <name> <surname> [admin|user]";

    public static bool IsCommand(string[] args) => args is ["migrate", ..] or ["create-user", ..];

    public static async Task<int> RunAsync(WebApplication app, string[] args)
    {
        await using var scope = app.Services.CreateAsyncScope();

        return args[0] == "migrate"
            ? await MigrateAsync(scope.ServiceProvider)
            : await CreateUserAsync(scope.ServiceProvider, args);
    }

    private static async Task<int> MigrateAsync(IServiceProvider services)
    {
        await services.GetRequiredService<AppDbContext>().Database.MigrateAsync();
        Console.WriteLine("Migrations applied.");
        return 0;
    }

    private static async Task<int> CreateUserAsync(IServiceProvider services, string[] args)
    {
        if (args.Length is not (4 or 5))
            return Fail(CreateUserUsage);

        UserRole? role = (args.Length == 5 ? args[4] : "admin").ToLowerInvariant() switch
        {
            "admin" => UserRole.Admin,
            "user" => UserRole.User,
            _ => null,
        };
        if (role is null)
            return Fail("role must be 'admin' or 'user'");

        var password = ReadPassword("Password: ");
        // Nobody sees what they type, so a slip would lock them out. A script does not mistype.
        if (!Console.IsInputRedirected && ReadPassword("Password again: ") != password)
            return Fail("the passwords do not match");

        try
        {
            var id = await services.GetRequiredService<ISender>()
                .Send(new CreateUserCommand(args[1], password, args[2], args[3], role.Value), CancellationToken.None);
            Console.WriteLine($"created {args[1]} ({role}) id={id}");
            return 0;
        }
        catch (ValidationFailedException e)
        {
            return Fail(string.Join(Environment.NewLine, e.Errors.SelectMany(x => x.Value)));
        }
        catch (ConflictException)
        {
            return Fail($"user already exists: {args[1]}");
        }
    }

    /// Reads without showing anything. From a pipe (a script) it takes the next line instead.
    private static string ReadPassword(string prompt)
    {
        if (Console.IsInputRedirected)
            return Console.ReadLine() ?? "";

        Console.Write(prompt);
        var password = new StringBuilder();
        while (true)
        {
            var key = Console.ReadKey(intercept: true); // intercept: the key is not printed
            if (key.Key == ConsoleKey.Enter)
                break;

            if (key.Key == ConsoleKey.Backspace)
            {
                if (password.Length > 0) password.Length--;
            }
            else if (!char.IsControl(key.KeyChar))
            {
                password.Append(key.KeyChar);
            }
        }

        Console.WriteLine();
        return password.ToString();
    }

    private static int Fail(string message)
    {
        Console.Error.WriteLine(message);
        return 1;
    }
}