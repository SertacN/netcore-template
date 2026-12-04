using App.Domain.Common;

namespace App.Application.Common.Abstractions;

public interface IRepository<T> where T : BaseEntity
{
    Task<T?> GetByIdAsync(Guid id, CancellationToken ct);
    void Add(T entity);
    void Remove(T entity);
}