using App.Domain.Reminders;

namespace App.Application.Features.Reminders;

/// Rules shared by Create and Update.
internal static class ReminderRules
{
    public const int MaxTags = 10; // a request rule only: the length of one tag is Tag.NameMaxLength

    /// "No note" has one spelling: null. An emptied box ("" or spaces) is stored as null, not "".
    public static string? NullIfBlank(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// "Work ", "work" and "WORK" are the same tag.
    /// ToLowerInvariant leaves the Turkish capital "İ" as it is, so it is mapped by hand first
    /// ("İş" = "iş"). Dotless "I / ı" cannot be told apart without knowing the language: "I" -> "i".
    public static string NormalizeTag(string name) => name.Trim().Replace('İ', 'i').ToLowerInvariant();

    /// Finds the user's tags by name, creates the missing ones and makes them the reminder's tags.
    /// Nothing is saved here: the caller's SaveChangesAsync writes it all in ONE transaction.
    public static async Task<IReadOnlyList<string>> ApplyTagsAsync(
        ITagRepository tags, IReminderRepository reminders, Guid userId, Guid reminderId,
        IEnumerable<string> names, CancellationToken ct)
    {
        var wanted = names.Select(NormalizeTag).Where(n => n.Length > 0).Distinct().Order().ToList();
        var found = await tags.GetByNamesAsync(userId, wanted, ct);

        foreach (var name in wanted.Where(n => found.All(t => t.Name != n)))
        {
            var tag = new Tag { UserId = userId, Name = name };
            tags.Add(tag);
            found.Add(tag);
        }

        // The ids exist already: Guids are created in .NET, not by the database.
        await reminders.SetTagsAsync(reminderId, found.Select(t => t.Id).ToList(), ct);
        return wanted;
    }

    public static async Task<IReadOnlyList<string>> TagNamesAsync(
        IReminderRepository reminders, Guid reminderId, CancellationToken ct)
    {
        var map = await reminders.GetTagNamesAsync([reminderId], ct);
        return map.TryGetValue(reminderId, out var names) ? names : Array.Empty<string>();
    }
}