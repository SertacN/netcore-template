using System.Text;
using App.Application.Common.Abstractions;
using App.Application.Common.Models;
using App.Domain.Users;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace App.Infrastructure.Auth;

internal sealed class JwtTokenService(IOptions<JwtOptions> options, TimeProvider time) : ITokenService
{
    private readonly JwtOptions _options = options.Value;
    private readonly JsonWebTokenHandler _handler = new();

    public TimeSpan RefreshTokenLifetimeFor(User user) => _options.RefreshTokenLifetimeFor(user.IsGuest);

    public string CreateAccessToken(User user)
    {
        var claims = new Dictionary<string, object>
        {
            [AppClaims.Subject] = user.Id.ToString(),
            [AppClaims.Role] = user.Role.ToClaimValue(),
            [AppClaims.TokenType] = "access",
        };
        if (user.IsGuest)
            claims[AppClaims.Guest] = "true"; // the "member" policy turns guests away by it

        return CreateToken(claims, _options.AccessSecret, _options.AccessTokenLifetime);
    }

    public string CreateRefreshToken(User user, Guid tokenId) => CreateToken(
        new Dictionary<string, object>
        {
            [AppClaims.Subject] = user.Id.ToString(),
            [AppClaims.TokenId] = tokenId.ToString(),
            [AppClaims.TokenType] = "refresh",
        },
        _options.RefreshSecret,
        RefreshTokenLifetimeFor(user));

    public async Task<RefreshTokenClaims?> ReadRefreshTokenAsync(string token)
    {
        var result =
            await _handler.ValidateTokenAsync(token, _options.CreateValidationParameters(_options.RefreshSecret));
        if (!result.IsValid || Claim(result.Claims, AppClaims.TokenType) != "refresh")
            return null;

        return Guid.TryParse(Claim(result.Claims, AppClaims.Subject), out var userId)
               && Guid.TryParse(Claim(result.Claims, AppClaims.TokenId), out var tokenId)
            ? new RefreshTokenClaims(userId, tokenId)
            : null;
    }

    private string CreateToken(Dictionary<string, object> claims, string secret, TimeSpan lifetime)
    {
        var now = time.GetUtcNow().UtcDateTime;
        return _handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            Claims = claims,
            IssuedAt = now,
            NotBefore = now,
            Expires = now + lifetime,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)), SecurityAlgorithms.HmacSha256),
        });
    }

    private static string? Claim(IDictionary<string, object> claims, string name) =>
        claims.TryGetValue(name, out var value) ? value as string : null;
}