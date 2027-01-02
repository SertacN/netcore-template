using System.Net.Http.Json;
using App.Application.Common.Abstractions;
using App.Application.Common.Messaging;
using App.Application.Features.Auth;
using App.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Testcontainers.PostgreSql;

namespace App.IntegrationTests.Support;

/// The real API on a real, throwaway PostgreSQL. Only the edges are replaced: the mail server,
/// the job queue and the background loops. Everything between them runs as in production.
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string Password = "Sifre1234";

    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:18-alpine").Build();
    private readonly DirectoryInfo _uploads = Directory.CreateTempSubdirectory("app-tests-");
    private int _clients;

    public SentEmails Emails { get; } = new();
    public QueuedJobs Jobs { get; } = new();

    public Task InitializeAsync() => _database.StartAsync();

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _database.DisposeAsync();
        _uploads.Delete(recursive: true);
    }

    // Development: its appsettings carry working keys, and migrations run on startup.
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(Environments.Development);
        builder.UseSetting("ConnectionStrings:Database", _database.GetConnectionString());
        builder.UseSetting("Storage:UploadDir", _uploads.FullName);
        builder.UseSetting("Proxy:Hops", "1"); // NewClient() plays the proxy: it sends X-Forwarded-For
        builder.UseSetting("ConnectionStrings:Redis", ""); // memory only: no leftovers from other runs
        builder.UseSetting("OpenTelemetry:Endpoint", ""); // tests send no telemetry
        builder.UseSetting("Serilog:MinimumLevel:Default", "Error");

        builder.ConfigureTestServices(services =>
        {
            services.Replace(ServiceDescriptor.Singleton<IEmailSender>(Emails));
            services.Replace(ServiceDescriptor.Singleton<IJobQueue>(Jobs));

            // Our own loops (BackgroundServices/) would work at a random moment; tests send the same
            // commands themselves. The web server is a hosted service too, hence the assembly check.
            foreach (var loop in services.Where(s => s.ServiceType == typeof(IHostedService)
                                                     && s.ImplementationType?.Assembly == typeof(Program).Assembly)
                         .ToList())
                services.Remove(loop);
        });
    }

    /// One client = one browser: its own cookies and its own address. The address matters because
    /// the rate limits count per IP; with a shared one, the sixth sign-up of the run would get a 429.
    public HttpClient NewClient()
    {
        var number = Interlocked.Increment(ref _clients);
        var client = CreateClient();
        client.DefaultRequestHeaders.Add("X-Forwarded-For", $"10.0.{number / 256}.{number % 256}");
        return client;
    }

    /// Signs up, opens the mailed link and returns the signed-in browser.
    public async Task<(HttpClient Client, UserDto User)> SignUpAsync()
    {
        var client = NewClient();
        var email = NewEmail();
        (await client.PostAsJsonAsync("/api/v1/auth/register", new { email, password = Password }))
            .EnsureSuccessStatusCode();
        await RunJobsAsync();

        var response = await client.PostAsJsonAsync("/api/v1/auth/verify-email",
            new { token = Emails.LastTokenTo(email) });
        response.EnsureSuccessStatusCode();
        return (client, (await response.Content.ReadFromJsonAsync<UserDto>())!);
    }

    /// Every test uses addresses of its own, so tests share one database without seeing each other.
    public static string NewEmail() => $"user-{Guid.NewGuid():N}@example.com";

    public Task RunJobsAsync() => Jobs.RunAllAsync(Services);

    /// Straight to the database: to arrange or check what no endpoint offers.
    public async Task<T> WithDbAsync<T>(Func<AppDbContext, Task<T>> work)
    {
        await using var scope = Services.CreateAsyncScope();
        return await work(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    /// What a background loop would send.
    public async Task<T> SendAsync<T>(IRequest<T> request)
    {
        await using var scope = Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ISender>().Send(request, CancellationToken.None);
    }
}

/// One API and one database for the whole run: starting them is the slow part.
[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "api";
}