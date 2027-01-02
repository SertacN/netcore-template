using App.IntegrationTests.Support;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace App.IntegrationTests;

/// Mistakes that compile and look fine in a review: a forgotten attribute, a forgotten migration.
[Collection(ApiCollection.Name)]
public sealed class ApiSurfaceTests(ApiFactory api)
{
    /// Auth is the one place strangers may call. A new public endpoint elsewhere has to be
    /// allowed here on purpose, and gets its own rate limit.
    [Fact]
    public void Only_auth_endpoints_are_open_to_strangers()
    {
        var open = ControllerEndpoints()
            .Where(e => e.Metadata.GetMetadata<IAuthorizeData>() is null)
            .ToList();

        Assert.NotEmpty(open);
        Assert.All(open, e => Assert.StartsWith("api/v1/auth/", e.RoutePattern.RawText));
        // Logout is the exception: it only ends the session whose token it is given.
        Assert.All(open.Where(e => !e.RoutePattern.RawText!.EndsWith("/logout", StringComparison.Ordinal)),
            e => Assert.True(e.Metadata.GetMetadata<EnableRateLimitingAttribute>() is not null,
                $"{e.RoutePattern.RawText} has no rate limit of its own"));
    }

    [Fact]
    public async Task Every_model_change_has_a_migration() =>
        Assert.False(await api.WithDbAsync(db => Task.FromResult(db.Database.HasPendingModelChanges())));

    private IEnumerable<RouteEndpoint> ControllerEndpoints() =>
        api.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(e => e.Metadata.GetMetadata<ControllerActionDescriptor>() is not null);
}