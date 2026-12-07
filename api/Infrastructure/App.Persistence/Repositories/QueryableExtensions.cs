using App.Application.Common.Models;
using Microsoft.EntityFrameworkCore;

namespace App.Persistence.Repositories;

internal static class QueryableExtensions
{
    // IOrderedQueryable, not IQueryable: paging an unordered query gives random pages, so
    // forgetting the OrderBy does not compile. End the ordering with a unique column
    // (ThenBy(x => x.Id)): rows with equal sort values could otherwise swap places between
    // two queries and show up on two pages, or on none.
    public static async Task<PagedResult<T>> ToPagedResultAsync<T>(
        this IOrderedQueryable<T> query, int page, int perPage, CancellationToken ct)
    {
        var total = await query.CountAsync(ct);
        var items = await query
            .Skip((page - 1) * perPage)
            .Take(perPage)
            .ToListAsync(ct);

        return new PagedResult<T>(items, page, perPage, total);
    }
}