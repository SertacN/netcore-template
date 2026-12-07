using App.Application.Common.Abstractions;
using App.Application.Common.Exceptions;
using App.Domain.Users;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace App.Infrastructure.Auth;

/// Verifies Google / Apple ID tokens offline, with the public keys each provider publishes.
/// A singleton: the keys are downloaded once and refreshed in the background (about daily).
internal sealed class ExternalIdentityVerifier(IOptions<ExternalAuthOptions> options) : IExternalIdentityVerifier
{
    private readonly JsonWebTokenHandler _handler = new();

    private readonly Dictionary<LoginProvider, Provider> _providers = new()
    {
        [LoginProvider.Google] = new(
            "https://accounts.google.com/.well-known/openid-configuration",
            ["https://accounts.google.com", "accounts.google.com"],
            Split(options.Value.GoogleClientIds)),
        [LoginProvider.Apple] = new(
            "https://appleid.apple.com/.well-known/openid-configuration",
            ["https://appleid.apple.com"],
            Split(options.Value.AppleClientIds)),
    };

    public async Task<ExternalIdentity?> VerifyAsync(LoginProvider provider, string idToken, CancellationToken ct)
    {
        if (!_providers.TryGetValue(provider, out var p) || p.ClientIds.Length == 0)
            throw new BadRequestException("external_provider_not_configured");

        var keys = await p.Metadata.GetConfigurationAsync(ct);
        var result = await _handler.ValidateTokenAsync(idToken, new TokenValidationParameters
        {
            ValidIssuers = p.Issuers,
            ValidAudiences = p.ClientIds, // issued for OUR app, not for some other site
            IssuerSigningKeys = keys.SigningKeys,
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ClockSkew = TimeSpan.FromMinutes(1),
        });

        if (!result.IsValid)
        {
            // Signed with a key we have not seen: the provider rotated its keys. Fetch them again.
            if (result.Exception is SecurityTokenSignatureKeyNotFoundException)
                p.Metadata.RequestRefresh();
            return null;
        }

        return Text(result.Claims, "sub") is { } subject
            ? new ExternalIdentity(subject, Text(result.Claims, "email"), IsTrue(result.Claims, "email_verified"),
                Text(result.Claims, "given_name"), Text(result.Claims, "family_name"))
            : null;
    }

    private static string? Text(IDictionary<string, object> claims, string name) =>
        claims.TryGetValue(name, out var value) ? value as string : null;

    // Google sends email_verified as true, Apple as "true": accept both.
    private static bool IsTrue(IDictionary<string, object> claims, string name) =>
        claims.TryGetValue(name, out var value)
        && (value is true || value is string text && bool.TryParse(text, out var parsed) && parsed);

    private static string[] Split(string value) =>
        value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private sealed class Provider(string metadataUrl, string[] issuers, string[] clientIds)
    {
        public string[] Issuers { get; } = issuers;
        public string[] ClientIds { get; } = clientIds;

        // Reads the provider's discovery document and its key set, and caches both.
        public ConfigurationManager<OpenIdConnectConfiguration> Metadata { get; } =
            new(metadataUrl, new OpenIdConnectConfigurationRetriever(), new HttpDocumentRetriever());
    }
}