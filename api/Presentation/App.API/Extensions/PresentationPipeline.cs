using App.API.Realtime;
using App.Domain.Users;
using App.Infrastructure.Storage;
using Hangfire;
using Hangfire.Dashboard;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;
using Scalar.AspNetCore;
using Serilog;

namespace App.API.Extensions;

public static class PresentationPipeline
{
    // THE ORDER MATTERS: every request walks this list top to bottom.
    public static WebApplication UsePresentation(this WebApplication app)
    {
        app.UseForwardedHeaders(); // the real client IP and scheme, before anyone reads them
        // Outside the exception handler, so it logs the status the client really got
        // (403, 409...). Inside, every expected error would be logged as a 500.
        app.UseSerilogRequestLogging(); // one log line per request, with its duration
        app.UseExceptionHandler(); // catches everything below -> ProblemDetails
        app.UseStatusCodePages(); // empty 401/404/429 responses get a ProblemDetails body too
        if (!app.Environment.IsDevelopment())
            app.UseHsts();
        UseSecurityHeaders(app);
        UseUploads(app); // static files: no auth, no rate limit needed
        app.UseRouting();
        app.UseCors();
        app.UseAuthentication(); // who are you?
        app.UseRateLimiter();
        app.UseAuthorization(); // ...and are you allowed?

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi(); // /openapi/v1.json
            app.MapScalarApiReference(); // /scalar: the interactive docs
        }

        app.MapControllers();
        app.MapHub<AppHub>(AppHub.Path);
        app.MapHealthChecks("/api/v1/health");
        app.MapHangfireDashboard("/api/hangfire", new DashboardOptions
        {
            Authorization = [new AdminDashboardFilter()],
        });

        return app;
    }

    private static void UseSecurityHeaders(WebApplication app) => app.Use(async (context, next) =>
    {
        var headers = context.Response.Headers;
        headers.XContentTypeOptions = "nosniff";
        headers.XFrameOptions = "DENY";
        headers["Referrer-Policy"] = "no-referrer";
        headers["Cross-Origin-Opener-Policy"] = "same-origin";
        await next(context);
    });

    private static void UseUploads(WebApplication app)
    {
        var root = app.Services.GetRequiredService<IOptions<StorageOptions>>().Value.RootPath;
        Directory.CreateDirectory(root);

        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = new PhysicalFileProvider(root),
            RequestPath = StorageOptions.PublicPath,
            OnPrepareResponse = context =>
            {
                // A new name on every upload means the content never changes: cache for a year.
                context.Context.Response.Headers.CacheControl = "public, max-age=31536000, immutable";
                context.Context.Response.Headers["Cross-Origin-Resource-Policy"] = "cross-origin";
            },
        });
    }

    private sealed class AdminDashboardFilter : IDashboardAuthorizationFilter
    {
        public bool Authorize(DashboardContext context) =>
            context.GetHttpContext().User.IsInRole(Roles.Admin);
    }
}