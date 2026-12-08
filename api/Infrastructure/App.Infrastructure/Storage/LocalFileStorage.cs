using System.Security.Cryptography;
using System.Text.RegularExpressions;
using App.Application.Common.Abstractions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace App.Infrastructure.Storage;

/// The ONLY class that touches the disk. Moving to S3 means rewriting this class only.
internal sealed partial class LocalFileStorage(IOptions<StorageOptions> options, ILogger<LocalFileStorage> logger)
    : IFileStorage
{
    // The only names we ever generate: "<prefix>-<24 hex>.<ext>". Deletes check it.
    [GeneratedRegex("^[a-z]+-[0-9a-f]{24}\\.[a-z0-9]+$")]
    private static partial Regex FileNamePattern();

    private string Root => options.Value.RootPath;

    public async Task<string> SaveAsync(string scope, string prefix, string extension, byte[] content,
        CancellationToken ct)
    {
        var directory = Path.Combine(Root, scope);
        Directory.CreateDirectory(directory);

        // A new name on every upload: the file never changes, so browsers may cache it forever.
        var fileName = $"{prefix}-{Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(12))}.{extension}";
        await File.WriteAllBytesAsync(Path.Combine(directory, fileName), content, ct);

        return $"{StorageOptions.PublicPath}/{scope}/{fileName}";
    }

    public Task DeleteAsync(string scope, string? url, CancellationToken ct)
    {
        var fileName = ResolveFileName(scope, url);
        if (fileName is null)
            return Task.CompletedTask;

        try
        {
            File.Delete(Path.Combine(Root, scope, fileName));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // A failed delete never fails the request: at worst an orphan file wastes disk.
            logger.LogWarning(ex, "Could not delete {Url}", url);
        }

        return Task.CompletedTask;
    }

    public Task DeleteScopeAsync(string scope, CancellationToken ct)
    {
        // Unlike DeleteAsync, a failure throws: the caller is a retried job, and a deleted
        // account's photos must not stay behind.
        var directory = ScopeDirectory(scope);
        if (Directory.Exists(directory))
            Directory.Delete(directory, recursive: true);
        return Task.CompletedTask;
    }

    public Task MoveScopeAsync(string fromScope, string toScope, CancellationToken ct)
    {
        var from = ScopeDirectory(fromScope);
        if (!Directory.Exists(from))
            return Task.CompletedTask; // no uploads, or moved already

        var to = ScopeDirectory(toScope);
        Directory.CreateDirectory(to);
        // The names are random: they never collide with the files already there.
        foreach (var file in Directory.EnumerateFiles(from))
            File.Move(file, Path.Combine(to, Path.GetFileName(file)), overwrite: true);
        Directory.Delete(from);
        return Task.CompletedTask;
    }

    public string UrlPrefix(string scope) => $"{StorageOptions.PublicPath}/{CheckScope(scope)}/";

    private string ScopeDirectory(string scope) => Path.Combine(Root, CheckScope(scope));

    // A scope is one folder name (a user id), never a path: "../" can never climb out of Root.
    private static string CheckScope(string scope) =>
        scope.Length > 0 && scope.IndexOfAny(['/', '\\', '.']) < 0
            ? scope
            : throw new ArgumentException("Not a storage scope.", nameof(scope));

    // Re-derives the path from the scope, so a forged URL can never reach another user's files.
    private static string? ResolveFileName(string scope, string? url)
    {
        var prefix = $"{StorageOptions.PublicPath}/{scope}/";
        if (url is null || !url.StartsWith(prefix, StringComparison.Ordinal))
            return null;

        var fileName = url[prefix.Length..];
        return FileNamePattern().IsMatch(fileName) ? fileName : null;
    }
}