using App.Application.Common.Emails;
using FluentValidation;

namespace App.Application.Features.Emails;

internal static class EmailTemplateRules
{
    public const int MaxRecipients = 100; // a simple send, not a campaign

    /// A system template's own placeholders; any other template gets the recipient's details.
    public static IReadOnlyList<EmailVariable> VariablesFor(string? key) =>
        (key is null ? null : SystemEmailTemplates.Find(key))?.Variables ?? SystemEmailTemplates.RecipientVariables;

    /// One "Body" error per placeholder problem: "unknown_variable:nmae", "missing_variable:link".
    public static void CheckPlaceholders<T>(ValidationContext<T> context, string? key, string? subject, string? body)
    {
        foreach (var problem in EmailPlaceholders.Check(subject ?? "", body ?? "", VariablesFor(key)))
            context.AddFailure("Body", problem);
    }
}