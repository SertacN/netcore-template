namespace App.Application.Common.Abstractions;

/// The only way the application touches files. Swapping disk for S3 = a new implementation.
public interface IFileStorage
{
    /// Saves under the scope (e.g. a user id) and returns the public URL.
    Task<string> SaveAsync(string scope, string prefix, string extension, byte[] content, CancellationToken ct);

    /// Silently ignores URLs that are not one of this scope's files.
    Task DeleteAsync(string scope, string? url, CancellationToken ct);

    /// Deletes every file of the scope (a deleted account's uploads). Throws on failure.
    Task DeleteScopeAsync(string scope, CancellationToken ct);

    /// Moves every file of one scope into another (a guest's uploads into the account).
    /// Safe to repeat: what was moved already is simply not there any more.
    Task MoveScopeAsync(string fromScope, string toScope, CancellationToken ct);

    /// The start of every URL in the scope ("/api/uploads/<scope>/"): rows that store such
    /// URLs rewrite it when their files move.
    string UrlPrefix(string scope);
}