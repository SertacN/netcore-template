using App.Domain.Users;

namespace App.Application.Common.Abstractions;

public interface ITokenService
{
    TimeSpan RefreshTokenLifetimeFor(User user); // a guest's is longer
    string CreateAccessToken(User user);
    string CreateRefreshToken(User user, Guid tokenId);

    /// Null when the token is forged, expired or not a refresh token.
    Task<RefreshTokenClaims?> ReadRefreshTokenAsync(string token);
}

public sealed record RefreshTokenClaims(Guid UserId, Guid TokenId);