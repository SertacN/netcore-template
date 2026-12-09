using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace App.Application.Features.Auth;

/// The secret in a mailed link: 32 random bytes, URL-safe. Only its SHA-256 hash is stored.
/// A fast hash is enough here, unlike for passwords: nobody can guess 256 random bits.
public static class OneTimeToken
{
    // The token itself is 43 characters; the cap only stops a huge value from being hashed.
    // The database never sees it: only the hash (64 characters) is stored.
    public const int MaxLength = 100;

    public static (string Token, string Hash) Create()
    {
        var token = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
        return (token, Hash(token));
    }

    public static string Hash(string token) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}