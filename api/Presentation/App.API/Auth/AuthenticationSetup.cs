using App.API.Realtime;
using App.Application.Common.Models;
using App.Infrastructure.Auth;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;

namespace App.API.Auth;

public static class AuthPolicies
{
    /// Signed in with a real identity, not as a guest: for what needs one (a password, suspension).
    public const string Member = "member";
}

public static class AuthenticationSetup
{
    public static IServiceCollection AddAppAuthentication(this IServiceCollection services)
    {
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();

        // Built from the validated JwtOptions, not read from configuration here:
        // a missing secret then fails with ValidateOnStart's clear message.
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((bearer, jwt) =>
            {
                bearer.MapInboundClaims = false; // keep "sub" and "role" exactly as we issued them
                bearer.TokenValidationParameters = jwt.Value.CreateValidationParameters(jwt.Value.AccessSecret);
                bearer.Events = new JwtBearerEvents
                {
                    // Where the access token comes from, in this order:
                    // 1. the httpOnly cookie (browsers)
                    // 2. ?access_token= on the SignalR hub (browsers cannot set headers on a WebSocket)
                    // 3. otherwise the handler reads "Authorization: Bearer ..." itself (mobile apps)
                    OnMessageReceived = context =>
                    {
                        var request = context.Request;
                        if (request.Cookies.TryGetValue(AuthCookies.AccessToken, out var cookie))
                            context.Token = cookie;
                        else if (request.Path.StartsWithSegments(AppHub.Path)
                                 && request.Query.TryGetValue("access_token", out var fromQuery))
                            context.Token = fromQuery.ToString();
                        return Task.CompletedTask;
                    },
                    // Second lock: a refresh token never passes as an access token.
                    OnTokenValidated = context =>
                    {
                        if (context.Principal?.FindFirst(AppClaims.TokenType)?.Value != "access")
                            context.Fail("unexpected_token_type");
                        return Task.CompletedTask;
                    },
                };
            });

        // [Authorize] = anyone signed in, guests too. [Authorize(Policy = AuthPolicies.Member)] = no guests.
        services.AddAuthorizationBuilder()
            .AddPolicy(AuthPolicies.Member, policy => policy
                .RequireAuthenticatedUser()
                .RequireAssertion(context => !context.User.HasClaim(AppClaims.Guest, "true")));
        return services;
    }
}