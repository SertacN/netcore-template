using System.ComponentModel.DataAnnotations;

namespace App.Infrastructure.Storage;

public sealed class StorageOptions
{
    public const string SectionName = "Storage";

    /// Served OUTSIDE /api/v1 on purpose: these URLs are saved in the database
    /// and must not move when the API version does.
    public const string PublicPath = "/api/uploads";

    [Required] public string UploadDir { get; init; } = "uploads";

    public string RootPath => Path.GetFullPath(UploadDir);
}