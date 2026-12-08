using System.ComponentModel.DataAnnotations;

namespace App.Infrastructure.Links;

public sealed class FrontendOptions
{
    public const string SectionName = "Frontend";

    /// Where the client app lives: "https://example.com". Mail links point here.
    [Required, Url]
    public string BaseUrl { get; init; } = "";
}