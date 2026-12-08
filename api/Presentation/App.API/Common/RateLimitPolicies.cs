using System.Threading.RateLimiting;

namespace App.API.Common;

public static class RateLimitPolicies
{
    public const string Register = "register";
    public const string Login = "login";
    public const string Refresh = "refresh";
    public const string AccountEmails = "account-emails";
    public const string MailLinks = "mail-links";
    public const string Guest = "guest";
    public const string Public = "public";
    public const string Uploads = "uploads";

    public static IServiceCollection AddAppRateLimiting(this IServiceCollection services) =>
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            // Applies to every request: a new endpoint is protected the moment it exists.
            options.GlobalLimiter =
                PartitionedRateLimiter.Create<HttpContext, string>(context =>
                    FixedWindow(context, 120, TimeSpan.FromMinutes(1)));

            // Public, guessable endpoints get much tighter budgets on top of the global one.
            options.AddPolicy(Register, context => FixedWindow(context, 5, TimeSpan.FromMinutes(15)));
            options.AddPolicy(Login, context => FixedWindow(context, 10, TimeSpan.FromMinutes(15)));
            // Every open tab refreshes once per 15 minutes, and an office shares one IP: keep it wide.
            options.AddPolicy(Refresh, context => FixedWindow(context, 100, TimeSpan.FromMinutes(15)));
            // Every call may send a mail: keep it tight, or the endpoint becomes a mail cannon.
            options.AddPolicy(AccountEmails, context => FixedWindow(context, 5, TimeSpan.FromMinutes(15)));
            // Mailed links carry 256 random bits: nothing to guess, so only a guard against floods.
            options.AddPolicy(MailLinks, context => FixedWindow(context, 20, TimeSpan.FromMinutes(15)));
            // A guest account costs nothing to open: without a budget, a script opens millions.
            options.AddPolicy(Guest, context => FixedWindow(context, 10, TimeSpan.FromHours(1)));
            options.AddPolicy(Public, context => FixedWindow(context, 60, TimeSpan.FromMinutes(1)));
            options.AddPolicy(Uploads, context => FixedWindow(context, 60, TimeSpan.FromMinutes(15)));
        });

    // One counter per client IP (the real one, thanks to UseForwardedHeaders behind a proxy).
    private static RateLimitPartition<string> FixedWindow(HttpContext context, int permits, TimeSpan window) =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = permits, Window = window });
}