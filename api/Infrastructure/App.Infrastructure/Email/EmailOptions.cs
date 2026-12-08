using System.ComponentModel.DataAnnotations;

namespace App.Infrastructure.Email;

public sealed class EmailOptions
{
    public const string SectionName = "Email";

    [Required] public string Host { get; init; } = "";
    [Range(1, 65535)] public int Port { get; init; } = 587;
    public string? Username { get; init; }
    public string? Password { get; init; }
    [Required] public string From { get; init; } = ""; // "App <no-reply@example.com>"

    /// Off only for a local catcher like Mailpit. On: never send a password over plain text.
    public bool RequireTls { get; init; } = true;
}