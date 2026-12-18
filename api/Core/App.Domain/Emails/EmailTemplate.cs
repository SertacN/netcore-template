using App.Domain.Common;

namespace App.Domain.Emails;

/// One template in ONE language: a template in three languages is three rows with the same Key.
/// System keys ("account.verification") are defined in code; their rows only replace or translate
/// the built-in text. Any other key is a template written in the panel.
public class EmailTemplate : BaseEntity
{
    public const int KeyMaxLength = 100;
    public const int NameMaxLength = 100;
    public const int SubjectMaxLength = 200;
    public const int BodyMaxLength = 20000;
    public const string KeyPattern = "^[a-z0-9]+([.-][a-z0-9]+)*$"; // "welcome-offer", "account.verification"

    public string Key { get; set; } = "";
    public string Language { get; set; } = ""; // BCP 47, normalized: "tr", "en-GB"
    public string Name { get; set; } = ""; // shown in the panel; the same on every language row
    public string Subject { get; set; } = "";
    public string Body { get; set; } = ""; // plain text with {{placeholders}}; the HTML is made when sending
}