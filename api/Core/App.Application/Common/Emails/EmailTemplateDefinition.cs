namespace App.Application.Common.Emails;

/// A placeholder a template may use: {{name}}. A required one must appear in the body
/// (a verification mail without its link is useless). Example fills the panel's preview.
public sealed record EmailVariable(string Key, bool Required, string Example);

/// A mail the system sends by itself: its key, a name for the panel, the placeholders it
/// offers and its built-in text (English, like every other text of the template).
public sealed record EmailTemplateDefinition(
    string Key,
    string Name,
    IReadOnlyList<EmailVariable> Variables,
    string DefaultSubject,
    string DefaultBody);