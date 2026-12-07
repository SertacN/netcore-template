using App.Application.Common.Abstractions;
using App.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace App.Persistence.Repositories;

internal class Repository<T>(AppDbContext db) : IRepository<T> where T : BaseEntity
{
    protected AppDbContext Db { get; } = db;
    protected DbSet<T> Set => Db.Set<T>();

    public Task<T?> GetByIdAsync(Guid id, CancellationToken ct) => Set.FirstOrDefaultAsync(x => x.Id == id, ct);
    public void Add(T entity) => Set.Add(entity);
    public void Remove(T entity) => Set.Remove(entity);
}