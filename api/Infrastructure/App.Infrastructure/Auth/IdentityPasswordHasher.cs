using App.Application.Common.Abstractions;
using Microsoft.AspNetCore.Identity;

namespace App.Infrastructure.Auth;

/// ASP.NET Core Identity's hasher: PBKDF2, a random salt per password, 100 000 iterations.
internal sealed class IdentityPasswordHasher : IPasswordHasher
{
    private static readonly object Owner = new();
    private readonly PasswordHasher<object> _inner = new();
    private readonly string _dummyHash;

    // A hash of a value nobody knows. Verified against when the e-mail does not exist,
    // so a miss costs the same time as a hit.
    public IdentityPasswordHasher() => _dummyHash = _inner.HashPassword(Owner, Guid.NewGuid().ToString());

    public string Hash(string password) => _inner.HashPassword(Owner, password);

    public bool Verify(string password, string? hash)
    {
        var result = _inner.VerifyHashedPassword(Owner, hash ?? _dummyHash, password);
        return hash is not null && result != PasswordVerificationResult.Failed;
    }
}