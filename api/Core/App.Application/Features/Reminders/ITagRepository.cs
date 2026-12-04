using App.Application.Common.Abstractions;
using App.Domain.Reminders;

namespace App.Application.Features.Reminders;

public interface ITagRepository : IRepository<Tag>
{
    Task<List<Tag>> GetByNamesAsync(Guid userId, IReadOnlyCollection<string> names, CancellationToken ct);

    /// Runs immediately. Moves one user's tags to another; a name both have becomes one tag.
    Task ReassignAsync(Guid fromUserId, Guid toUserId, CancellationToken ct);
}