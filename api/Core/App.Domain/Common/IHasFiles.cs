namespace App.Domain.Common;

/// A row that points at uploaded files. When the row is deleted for good, its files go too.
public interface IHasFiles
{
    Guid UserId { get; } // the owner: the files live in their storage scope
    IEnumerable<string?> FileUrls { get; } // null entries (no file) are skipped
}