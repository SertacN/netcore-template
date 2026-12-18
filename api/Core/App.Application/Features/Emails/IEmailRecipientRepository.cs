namespace App.Application.Features.Emails;

public sealed record EmailRecipient(string Email, string? Name, string? Surname);

public interface IEmailRecipientRepository
{
    /// The members among `userIds` that have an address. Guests and unknown ids are skipped.
    Task<IReadOnlyList<EmailRecipient>> ListAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct);
}