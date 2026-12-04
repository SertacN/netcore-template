namespace App.Application.Common.Models;

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PerPage, int Total)
{
    public const int MaxPerPage = 100;

    public int TotalPages => PerPage == 0 ? 0 : (int)Math.Ceiling(Total / (double)PerPage);

    public PagedResult<TOut> Map<TOut>(Func<T, TOut> map) =>
        new(Items.Select(map).ToList(), Page, PerPage, Total);
}