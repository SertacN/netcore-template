namespace App.Application.Common.Abstractions;

/// Commits every change the repositories collected, in one transaction.
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}