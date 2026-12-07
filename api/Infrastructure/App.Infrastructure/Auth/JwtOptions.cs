using System.ComponentModel.DataAnnotations;
using System.Text;
using App.Application.Common.Models;
using Microsoft.IdentityModel.Tokens;

namespace App.Infrastructure.Auth;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required] public string Issuer { get; init; } = "app";
    [Required] public string Audience { get; init; } = "app";

    // Two secrets: a refresh token can never pass where an access token is expected.
    [Required, MinLength(32)] public string AccessSecret { get; init; } = "";
    [Required, MinLength(32)] public string RefreshSecret { get; init; } = "";

    public TimeSpan AccessTokenLifetime { get; init; } = TimeSpan.FromMinutes(15);
    public TimeSpan RefreshTokenLifetime { get; init; } = TimeSpan.FromDays(30);

    // A guest's refresh token is its ONLY key: it lives longer. Every refresh issues a new one,
    // so a guest who opens the app now and then never runs out.
    public TimeSpan GuestRefreshTokenLifetime { get; init; } = TimeSpan.FromDays(365);

    public TimeSpan RefreshTokenLifetimeFor(bool guest) => guest ? GuestRefreshTokenLifetime : RefreshTokenLifetime;

    public TokenValidationParameters CreateValidationParameters(string secret) => new()
    {
        ValidIssuer = Issuer,
        ValidAudience = Audience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)),
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ClockSkew = TimeSpan.FromSeconds(30),
        NameClaimType = AppClaims.Subject,
        RoleClaimType = AppClaims.Role,
    };
}